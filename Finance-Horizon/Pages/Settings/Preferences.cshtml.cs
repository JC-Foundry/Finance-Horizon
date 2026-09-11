using Finance_Horizon.Services;
using Finance_Horizon.Services.Snapshots;
using JC.Web.UI.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Finance_Horizon.Pages.Settings;

/// <summary>
/// Per-user application settings. Each setting saves on its own, matching the service, where every
/// setting has its own update method rather than one write covering all of them.
/// </summary>
/// <remarks>
/// A card posts only its own field, so every other bound property arrives at its default. That is
/// harmless on the success path, which redirects and re-reads, but any path that re-renders has to
/// reload the rest first or it would show the defaults back to the user as though they were saved.
/// </remarks>
public class PreferencesModel : PageModel
{
    private readonly AppSettingsService _settings;
    private readonly SnapshotRecordCache _recordCache;

    public PreferencesModel(AppSettingsService settings,
        SnapshotRecordCache recordCache)
    {
        _settings = settings;
        _recordCache = recordCache;
    }

    [BindProperty]
    public ushort SnapshotDay { get; set; }

    [BindProperty]
    public bool OffsetSnapshotMonth { get; set; }

    [BindProperty]
    public bool RecordAfterPayDay { get; set; }

    [BindProperty]
    public bool EmailNotificationsEnabled { get; set; }

    [TempData]
    public string? StatusMessage { get; set; }

    public async Task OnGetAsync()
        => await LoadAsync();

    public async Task<IActionResult> OnPostSnapshotDayAsync()
    {
        // Binding failure already carries its own message, so the service is not asked to validate
        // a value that never parsed.
        if (!ModelState.IsValid)
            return await ReloadAsync(keepSnapshotDay: true);

        // Flat properties rather than an Input model, so there is no prefix for the wrapper to add:
        // the service writes against "SnapshotDay", which is the key asp-validation-for reads.
        var modelState = new ModelStateWrapper(ModelState, ignorePrefix: true);

        if (!await _settings.TryUpdateSnapshotDay(SnapshotDay, modelState))
            return await ReloadAsync(keepSnapshotDay: true);

        // A new day moves the snapshot window, so what the record cache holds may belong to the old one.
        _recordCache.Invalidate();
        return Saved("Snapshot day saved.");
    }

    public async Task<IActionResult> OnPostOffsetSnapshotMonthAsync()
    {
        await _settings.UpdateOffsetSnapshotMonth(OffsetSnapshotMonth);

        // Changes which month the open window records, so the cached answers are for a different month.
        _recordCache.Invalidate();
        return Saved("Snapshot month saved.");
    }

    public async Task<IActionResult> OnPostRecordAfterPayDayAsync()
    {
        await _settings.UpdateRecordAfterPayDay(RecordAfterPayDay);
        return Saved("Recording convention saved.");
    }

    public async Task<IActionResult> OnPostEmailNotificationsAsync()
    {
        await _settings.UpdateEmailNotificationsEnabled(EmailNotificationsEnabled);
        return Saved("Email notifications saved.");
    }

    // Redirect rather than re-render, so a refresh cannot repeat the write and the other cards are
    // read back from the database rather than shown at their unposted defaults.
    private IActionResult Saved(string message)
    {
        StatusMessage = message;
        return RedirectToPage();
    }

    private async Task<IActionResult> ReloadAsync(bool keepSnapshotDay)
    {
        await LoadAsync(keepSnapshotDay);
        return Page();
    }

    private async Task LoadAsync(bool keepSnapshotDay = false)
    {
        var settings = await _settings.GetAppSettings();

        // What the user typed is left in place where the page is being redrawn to show them an
        // error about it; replacing it with the stored value would hide what they got wrong.
        if (!keepSnapshotDay)
            SnapshotDay = settings.SnapshotDay;

        OffsetSnapshotMonth = settings.OffsetSnapshotMonth;
        RecordAfterPayDay = settings.RecordAfterPayDay;
        EmailNotificationsEnabled = settings.EmailNotificationsEnabled;
    }
}
