using System.Globalization;
using System.Text;
using FH.Data.Helpers;
using FH.Data.Models;
using Finance_Horizon.Models.Import;
using Finance_Horizon.Services;
using Finance_Horizon.Services.Snapshots.Import;
using JC.Web.UI.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Finance_Horizon.Pages.History;

/// <summary>
/// Importing history: download a file with every month and account already filled in, type the figures into
/// it, and send it back.
/// </summary>
/// <remarks>
/// Nothing here overwrites. A month already recorded is left out of the file, and passed over if it turns up
/// in one anyway, so the same file can be corrected and sent again without doubling anything up.
/// </remarks>
public class ImportModel : PageModel
{
    // What a browser's month input posts and reads
    private const string MonthInputFormat = "yyyy-MM";

    private readonly SnapshotImportGeneration _generation;
    private readonly SnapshotImportService _import;
    private readonly AppSettingsService _settings;

    public ImportModel(SnapshotImportGeneration generation,
        SnapshotImportService import,
        AppSettingsService settings)
    {
        _generation = generation;
        _import = import;
        _settings = settings;
    }

    [BindProperty]
    public string? FromMonth { get; set; }

    [BindProperty]
    public string? ToMonth { get; set; }

    /// <summary>
    /// The file being sent back, filled in.
    /// </summary>
    /// <remarks>
    /// Deliberately not called File: that name would hide <see cref="PageModel.File(byte[], string, string)"/>,
    /// which is what serves the download.
    /// </remarks>
    [BindProperty]
    public IFormFile? ImportFile { get; set; }

    /// <summary>The earliest month a snapshot can belong to, for the month pickers.</summary>
    public string EarliestMonth { get; } = $"{DateHelper.MinYear:0000}-01";

    /// <summary>The latest month that can be imported: the one before the open window.</summary>
    public string LatestMonth { get; private set; } = string.Empty;

    /// <summary>The month Record Snapshot is asking for, which is where importing stops.</summary>
    public DateTime OpenWindow { get; private set; }

    /// <summary>What the last import did. Null until one has been tried.</summary>
    public SnapshotImportResult? Result { get; private set; }

    /// <summary>Said when something was actually recorded.</summary>
    public string? SuccessMessage
    {
        get
        {
            if (Result is not { HasErrors: false, Imported: > 0 } result)
                return null;

            var message = result.Imported == 1
                ? "Imported 1 snapshot"
                : $"Imported {result.Imported} snapshots";

            if (result.Notes > 0)
                message += result.Notes == 1 ? " and 1 note" : $" and {result.Notes} notes";

            return $"{message}.";
        }
    }

    /// <summary>
    /// Said when the file was read but held nothing new: every line blank, or already recorded.
    /// </summary>
    public string? InfoMessage
        => Result is { HasErrors: false, Imported: 0 }
            ? "Nothing new to import. Every line was either left blank or already recorded."
            : null;

    public async Task OnGetAsync()
        => await LoadAsync();

    /// <summary>
    /// Builds the file and sends it back as a download.
    /// </summary>
    /// <remarks>
    /// A download leaves the page where it was, so anything worth saying about the range has to be said
    /// before it is chosen rather than after. The limit is stated under the pickers for that reason.
    /// </remarks>
    public async Task<IActionResult> OnPostGenerateAsync()
    {
        var modelState = new ModelStateWrapper(ModelState, ignorePrefix: true);

        if (!TryReadMonth(FromMonth, nameof(FromMonth), "first", modelState, out var from)
            | !TryReadMonth(ToMonth, nameof(ToMonth), "last", modelState, out var to))
            return await ReloadAsync();

        var template = await _generation.TryGenerateImportFile(
            (ushort)from.Year, (ushort)from.Month, (ushort)to.Year, (ushort)to.Month, modelState);

        if (template is null)
            return await ReloadAsync();

        if (template.IsEmpty)
        {
            modelState.AddModelError(nameof(FromMonth),
                "There is nothing to fill in for those months. Everything in that range is already recorded.");
            return await ReloadAsync();
        }

        // A byte order mark, so a spreadsheet reads it as UTF-8 rather than guessing and mangling any
        // accented character in an account name
        var bytes = Encoding.UTF8.GetPreamble()
            .Concat(Encoding.UTF8.GetBytes(template.Csv))
            .ToArray();

        var name = $"financial-horizon-history-{template.From:yyyy-MM}-to-{template.To:yyyy-MM}.csv";

        return File(bytes, SnapshotImportCsv.ContentType, name);
    }

    public async Task<IActionResult> OnPostImportAsync()
    {
        var modelState = new ModelStateWrapper(ModelState, ignorePrefix: true);

        Result = await _import.TryImport(ImportFile, modelState);

        if (Result is { HasErrors: true })
            modelState.AddModelError(string.Empty, Result.Errors.Count == 1
                ? "Nothing was imported. One line could not be used, and is set out below."
                : $"Nothing was imported. {Result.Errors.Count} lines could not be used, and are set out below.");

        return await ReloadAsync();
    }

    #region Private Methods

    // Both months are read before either is reported on, so a form with two problems says so once. The
    // single | rather than || is what keeps the second from being skipped.
    private static bool TryReadMonth(string? value, string key, string which,
        ModelStateWrapper modelState, out DateTime month)
    {
        if (DateTime.TryParseExact(value, MonthInputFormat, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out month))
            return true;

        modelState.AddModelError(key, $"Choose the {which} month.");
        return false;
    }

    private async Task<IActionResult> ReloadAsync()
    {
        await LoadAsync();
        return Page();
    }

    private async Task LoadAsync()
    {
        OpenWindow = DateHelper.GetSnapshotPeriod(await _settings.GetSnapshotSettings());
        LatestMonth = OpenWindow.AddMonths(-1).ToString(MonthInputFormat, CultureInfo.InvariantCulture);
    }

    #endregion
}
