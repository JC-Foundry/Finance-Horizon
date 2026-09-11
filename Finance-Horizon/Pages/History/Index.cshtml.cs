using System.Globalization;
using Finance_Horizon.Helpers;
using Finance_Horizon.Services;
using Finance_Horizon.Services.Snapshots;
using JC.Web.UI.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Finance_Horizon.Pages.History;

/// <summary>
/// The snapshot ledger, which is not built yet. For now it holds the way in to filling in an earlier month.
/// </summary>
/// <remarks>
/// The month picker is a stopgap. Once the ledger lists each month and shows the gaps, each missing month
/// offers its own way in and the picker goes.
/// </remarks>
public class IndexModel : PageModel
{
    // What a browser's month input posts and reads
    private const string MonthInputFormat = "yyyy-MM";

    // The earliest month a snapshot can belong to, matching SnapshotBase
    public const string EarliestMonth = "2010-01";

    private readonly SnapshotRecordService _recorder;
    private readonly AppSettingsService _settings;

    public IndexModel(SnapshotRecordService recorder,
        AppSettingsService settings)
    {
        _recorder = recorder;
        _settings = settings;
    }

    /// <summary>The month picked, in the month input's own format.</summary>
    [BindProperty]
    public string? Month { get; set; }

    /// <summary>The latest month that can be filled in from here: the one before the open window.</summary>
    public string LatestMonth { get; private set; } = string.Empty;

    public async Task OnGetAsync()
        => await LoadAsync();

    public async Task<IActionResult> OnPostFillInAsync()
    {
        // A flat property rather than an Input model, so there is no prefix for the wrapper to add
        var modelState = new ModelStateWrapper(ModelState, ignorePrefix: true);

        if (!DateTime.TryParseExact(Month, MonthInputFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var picked))
        {
            modelState.AddModelError(nameof(Month), "Choose a month.");
            return await ReloadAsync();
        }

        var session = await _recorder.TryStartHistoricalRun((ushort)picked.Year, (ushort)picked.Month, modelState);
        if (session == null)
            return await ReloadAsync();

        return RedirectToPage(NavHelper.SnapshotsIndexPage, new { session });
    }

    private async Task<IActionResult> ReloadAsync()
    {
        await LoadAsync();
        return Page();
    }

    private async Task LoadAsync()
    {
        var openWindow = DateHelper.GetSnapshotPeriod(await _settings.GetSnapshotSettings());
        LatestMonth = openWindow.AddMonths(-1).ToString(MonthInputFormat, CultureInfo.InvariantCulture);
    }
}
