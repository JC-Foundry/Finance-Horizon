using FH.Data.Helpers;
using FH.Data.Models;
using Finance_Horizon.Helpers;
using Finance_Horizon.Models;
using Finance_Horizon.Services;
using Finance_Horizon.Services.Snapshots;
using JC.Web.UI.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Finance_Horizon.Pages.History;

/// <summary>
/// The snapshot ledger: every month of a year, what stands against each account, and where the gaps are.
/// Filling in a month you missed starts here.
/// </summary>
/// <remarks>
/// The year comes from the route, and defaults to the real calendar year. Note that this is not the same as
/// the year the recorder is working in: for the first weeks of a January the open window still belongs to
/// December, so the default lands on a year with nothing in it yet and the page says so.
/// </remarks>
public class IndexModel : PageModel
{
    /// <summary>
    /// The latest year the ledger will show. Nothing after the real year can hold a snapshot, so there is
    /// nothing beyond it to page to.
    /// </summary>
    private static int LatestYear => DateTime.Now.Year;

    private readonly SnapshotLedgerService _ledger;
    private readonly SnapshotRecordService _recorder;
    private readonly AppSettingsService _settings;

    public IndexModel(SnapshotLedgerService ledger,
        SnapshotRecordService recorder,
        AppSettingsService settings)
    {
        _ledger = ledger;
        _recorder = recorder;
        _settings = settings;
    }

    /// <summary>The year on screen.</summary>
    public int Year { get; private set; } = LatestYear;

    /// <summary>The year the back arrow leads to, or null at the earliest year a snapshot can belong to.</summary>
    public int? PreviousYear => Year > DateHelper.MinYear ? Year - 1 : null;

    /// <summary>The year the forward arrow leads to, or null once the ledger is on the real year.</summary>
    public int? NextYear => Year < LatestYear ? Year + 1 : null;

    public SnapshotLedgerYear Ledger { get; private set; } = SnapshotLedgerYear.Empty((ushort)LatestYear);

    /// <summary>The month Record Snapshot is currently asking for, as the first day of it.</summary>
    public DateTime OpenWindow { get; private set; }

    /// <summary>
    /// The months the ledger lists, newest first, and whether each is the open window.
    /// </summary>
    /// <remarks>
    /// A month after the open window has not happened yet, so it holds nothing and cannot be filled in, and
    /// is left out here. The service still returns all twelve; which of them belong on screen is this page's
    /// business alone.
    /// </remarks>
    public IReadOnlyList<(SnapshotLedgerMonth Month, bool IsOpenWindow)> LedgerMonths { get; private set; } = [];

    /// <summary>
    /// All twelve months in calendar order for the strip, and whether each is still to come.
    /// </summary>
    /// <remarks>
    /// The strip keeps every month so the year reads as a year. One still to come is marked rather than
    /// linked, since there is nothing below to jump to.
    /// </remarks>
    public IReadOnlyList<(SnapshotLedgerMonth Month, bool IsToCome)> NavMonths { get; private set; } = [];

    [TempData]
    public string? StatusMessage { get; set; }

    /// <summary>
    /// Shows a year, first settling on the one address that represents it.
    /// </summary>
    /// <remarks>
    /// One address per year. The current year is the bare page, which is what This Year means, and a year
    /// outside the range settles on the one actually shown. Redirecting rather than rendering is what keeps
    /// the navigation from having to reason about two addresses meaning the same thing: This Year is then
    /// current exactly where the address carries no year, with nothing to special-case.
    /// <para>
    /// An empty route value drops an optional segment, which is also what stops link generation reusing the
    /// year already on the address and redirecting to the page it came from.
    /// </para>
    /// </remarks>
    public async Task<IActionResult> OnGetAsync(int? year)
    {
        var navigation = NavHelper.GetYearNavigation(year);
        var canonicalYear = navigation.IsThisYear ? null : (int?)navigation.ViewingYear;

        if (year != canonicalYear)
            return RedirectToPage(NavHelper.HistoryIndexPage,
                new { year = canonicalYear?.ToString() ?? string.Empty });

        Year = navigation.ViewingYear;
        await LoadAsync();
        return Page();
    }

    /// <summary>
    /// Starts filling in one of the year's months, handing the rest of the pass to the recorder.
    /// </summary>
    /// <remarks>
    /// The month is refused where it is the open window or later, which the recorder decides rather than this
    /// page. Those months belong to Record Snapshot, whose cache would not hear about a snapshot saved through
    /// a session.
    /// </remarks>
    public async Task<IActionResult> OnPostFillInAsync(int? year, ushort month)
    {
        Year = ResolveYear(year);

        // A handler argument rather than an input model, so there is no prefix for the wrapper to add
        var modelState = new ModelStateWrapper(ModelState, ignorePrefix: true);

        var session = await _recorder.TryStartHistoricalRun((ushort)Year, month, modelState);
        if (session != null)
            return RedirectToPage(NavHelper.SnapshotsIndexPage, new { session });

        // The recorder wrote the reason into model state, which the page renders through the validation
        // summary. Nothing to lift out of it here.
        await LoadAsync();
        return Page();
    }

    /// <summary>
    /// The year to show, defaulting to the real one.
    /// </summary>
    /// <remarks>
    /// Taken from the same helper the rail builds its years with, so the page and the navigation cannot
    /// disagree about which year is being looked at. Out of range clamps rather than refusing: the arrows
    /// and the rail both stop at either end, so a year outside them only arrives from a hand-edited
    /// address, and the nearest year it could have meant beats an error page.
    /// </remarks>
    private static int ResolveYear(int? year)
        => NavHelper.GetYearNavigation(year).ViewingYear;

    private async Task LoadAsync()
    {
        Ledger = await _ledger.GetSnapshotLedgerForYear((ushort)Year);
        OpenWindow = DateHelper.GetSnapshotPeriod(await _settings.GetSnapshotSettings());

        // The same comparison TryStartHistoricalRun makes, so the page cannot offer a month the recorder
        // would then refuse. The year is part of it: once the ledger can be moved between years, a month
        // number on its own says nothing about whether it has happened.
        LedgerMonths = Ledger.Months
            .Where(m => StartOf(m) <= OpenWindow)
            .Select(m => (Month: m, IsOpenWindow: StartOf(m) == OpenWindow))
            .ToList()
            .AsReadOnly();

        NavMonths = Ledger.MonthsInCalendarOrder
            .Select(m => (Month: m, IsToCome: StartOf(m) > OpenWindow))
            .ToList()
            .AsReadOnly();
    }

    private DateTime StartOf(SnapshotLedgerMonth month) => new(Year, month.Month, 1);
}
