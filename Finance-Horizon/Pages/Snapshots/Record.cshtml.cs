using FH.Data.Models;
using Finance_Horizon.Models.InputModels;
using Finance_Horizon.Models.ViewModels;
using Finance_Horizon.Services;
using Finance_Horizon.Services.Snapshots;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Finance_Horizon.Pages.Snapshots;

/// <summary>
/// The recorder: one account at a time, moving forward through the list until nothing is left, then back to
/// the overview.
/// </summary>
/// <remarks>
/// With no account in the address it starts at the first account still waiting. Saving or skipping moves on
/// to the next waiting account after this one, never back, so a skipped account waits for the next pass
/// rather than coming straight round again.
/// <para>
/// Works through the open window's month, or the earlier month behind a session. The session travels on every
/// link, form and redirect, so the whole pass stays on the same month.
/// </para>
/// </remarks>
public class RecordModel : PageModel
{
    private readonly SnapshotRecordService _recorder;
    private readonly AppSettingsService _settings;

    public RecordModel(SnapshotRecordService recorder,
        AppSettingsService settings)
    {
        _recorder = recorder;
        _settings = settings;
    }

    [BindProperty]
    public SnapshotInputModel Input { get; set; } = new();

    /// <summary>The month being worked through.</summary>
    public SnapshotRun? Run { get; private set; }

    /// <summary>The session from the address, carried on everything the page links or posts to.</summary>
    public string? Session { get; private set; }

    /// <summary>The account being asked about.</summary>
    public AccountViewModel? Account { get; private set; }

    /// <summary>The user's recording convention, stated back so it is kept to month after month.</summary>
    public bool RecordAfterPayDay { get; private set; }

    /// <summary>Where the account sits in the list, counting from one.</summary>
    public int Position { get; private set; }

    [TempData]
    public string? StatusMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(string? accountId, string? session)
    {
        Session = session;

        // Null when the session has ended, which the overview explains
        var run = await _recorder.GetRun(session);
        if (run == null)
            return RedirectToOverview();

        // Null when everything is recorded, there are no accounts, or the account asked for no longer needs one
        var account = run.FindRequired(accountId);
        if (account == null)
            return RedirectToOverview();

        return await DisplayAsync(run, account);
    }

    public async Task<IActionResult> OnGetSkipAsync(string accountId, string? session)
    {
        Session = session;

        var run = await _recorder.GetRun(session);
        return run == null
            ? RedirectToOverview()
            : await MoveOnFromAsync(run, accountId);
    }

    public async Task<IActionResult> OnPostAsync(string? accountId, string? session)
    {
        Session = session;

        // The form always posts to its own account's address, so a post without one did not come from it
        if (string.IsNullOrWhiteSpace(accountId))
            return RedirectToPage(new { session });

        var run = await _recorder.GetRun(session);
        if (run == null)
            return RedirectToOverview();

        var account = run.FindRequired(accountId);
        if (account == null)
        {
            // Most likely a second click or another tab got there first, so move on rather than save it twice
            StatusMessage = "That account's snapshot was already saved.";
            return await MoveOnFromAsync(run, accountId);
        }

        // Required on the input model, so a missing amount has already failed validation
        if (!ModelState.IsValid || Input.Amount is not { } amount)
            return await DisplayAsync(run, account);

        if (!await _recorder.TryRecordSnapshot(session, account.Id, amount, Input.Note))
        {
            ModelState.AddModelError(string.Empty, "Your snapshot could not be saved. Please try again.");
            return await DisplayAsync(run, account);
        }

        return await MoveOnFromAsync(run, account.Id);
    }

    // The next account still waiting after this one, or the overview once the end of the list is reached
    private async Task<IActionResult> MoveOnFromAsync(SnapshotRun run, string accountId)
    {
        var next = run.FindRequiredAfter(accountId);
        if (next != null)
            return RedirectToPage("Record", new { accountId = next.Id, session = Session });

        // Read again rather than trusting the run from the start of this request, which still counts an account
        // saved during it as waiting. Only forward is searched, so anything still waiting was passed over.
        var latest = await _recorder.GetRun(Session);
        if (latest?.Entries.Any(e => e.IsSnapshotRequired) == true)
            StatusMessage ??= "You have reached the end of your accounts. Any you skipped are still waiting below.";

        return RedirectToOverview();
    }

    private IActionResult RedirectToOverview()
        => RedirectToPage("Index", new { session = Session });

    private async Task<IActionResult> DisplayAsync(SnapshotRun run, FinanceAccount account)
    {
        Run = run;
        RecordAfterPayDay = await _settings.GetRecordAfterPayDay();
        Position = run.PositionOf(account.Id);
        Account = new AccountViewModel(account);
        return Page();
    }
}
