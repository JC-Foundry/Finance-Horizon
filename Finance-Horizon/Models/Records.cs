using FH.Data.Enums;
using FH.Data.Helpers;
using Finance_Horizon.Models.ViewModels;
using Finance_Horizon.Models.ViewModels.Snapshots;
using JC.Core.Extensions;

namespace Finance_Horizon.Models;

/// <summary>
/// A single navigation entry, rendered by the top bar and the side rail.
/// </summary>
/// <param name="Label">The text shown to the user.</param>
/// <param name="Icon">A Bootstrap Icons class, for example <c>bi bi-gear</c>.</param>
/// <param name="Page">The Razor page to link to. Null for an entry that leaves the application.</param>
/// <param name="Href">An absolute URL, used only where <paramref name="Page"/> is null.</param>
/// <remarks>
/// A page path rather than a URL, so active state is decided by comparing route values instead of
/// matching strings against the request path.
/// </remarks>
public record NavLink(string Label, string Icon, string? Page = null, string? Href = null)
{
    /// <summary>
    /// Route values the link carries, and the ones its active state is matched on.
    /// </summary>
    /// <remarks>
    /// Never null, because the anchor tag helper reads it directly. It is what lets one page appear in a
    /// rail more than once: History is both <c>/history</c> and <c>/history/{year}</c>, and every year entry
    /// shares a page path with all the others.
    /// </remarks>
    public IDictionary<string, string> RouteValues { get; init; } = new Dictionary<string, string>();

    /// <summary>
    /// Whether the entry declares its route values in full.
    /// </summary>
    /// <remarks>
    /// Two effects, both needed by entries that share a page and are told apart by nothing else.
    /// <para>
    /// Its address clears any route value it does not declare. Link generation otherwise reuses whatever
    /// the current address carries, so an entry pointing at the bare page would quietly generate the year
    /// page you were already on.
    /// </para>
    /// <para>
    /// Its active state requires the address to carry exactly the declared values, rather than matching on
    /// the page alone. Off by default, so everything else keeps matching its page however that page is
    /// addressed, which is what the mobile panel's section list needs: History is still the section being
    /// stood in whatever year it shows.
    /// </para>
    /// </remarks>
    public bool ExactRouteValues { get; init; }

    /// <summary>A rule between groups of entries rather than an entry itself.</summary>
    public bool IsDivider { get; init; }

    public static readonly NavLink Divider = new(string.Empty, string.Empty) { IsDivider = true };
}

/// <summary>
/// The years the History rail offers, and which one is being looked at.
/// </summary>
/// <param name="Years">The sliding window of years, newest first. Empty where the range cannot be filled.</param>
/// <param name="ViewingYear">The year on screen, already clamped to the range a snapshot can belong to.</param>
/// <param name="IsThisYear">
/// Whether the window is the current year's. The History page redirects the current year's own address to
/// the bare one, so in practice this is reached through the index, but it is worked out from the year
/// rather than from the absence of one, and so stays right if it is ever called directly.
/// </param>
public record YearNavigation(IReadOnlyList<int> Years, int ViewingYear, bool IsThisYear);

/// <summary>
/// A policy document, ready to render.
/// </summary>
/// <param name="Html">The document converted from Markdown and sanitised.</param>
/// <param name="LastUpdated">
/// When the file last changed, already written for a reader. Null where that could not be read from the file.
/// </param>
public record PolicyDocument(string Html, string? LastUpdated);

/// <summary>
/// What the snapshot prompt asks for: the open window's month, while any of its accounts still needs a snapshot.
/// </summary>
/// <param name="Period">The month being asked for, as the first day of that month.</param>
/// <param name="RecordedCount">How many of the month's accounts have a snapshot for it.</param>
/// <param name="AccountCount">How many accounts the month asks about.</param>
/// <param name="LastDay">The last day the month can be recorded from Record Snapshot, before the window moves on.</param>
public record SnapshotPrompt(DateTime Period, int RecordedCount, int AccountCount, DateTime LastDay)
{
    public bool IsStarted => RecordedCount > 0;
}



public record SnapshotKey(string? AccountId, ushort? Year, ushort? Month)
{
    public static SnapshotKey? None => null;
    public static SnapshotKey AccountFilter(string accountId) 
        => new SnapshotKey(accountId, null, null);
    public static SnapshotKey YearFilter(ushort year) 
        => new SnapshotKey(null, year, null);
    public static SnapshotKey MonthFilter(ushort month) 
        => new SnapshotKey(null, null, month);
    
    public static SnapshotKey DateFilter(ushort year, ushort month) 
        => new SnapshotKey(null, year, month);
    
    public static SnapshotKey All(string accountId, ushort year, ushort month) 
        => new SnapshotKey(accountId, year, month);
    
    public bool HasAccountId => AccountId != null;
    public bool HasYear => Year != null;
    public bool HasMonth => Month != null;
    public bool HasDate => HasYear && HasMonth;
    public bool IsComplete => HasAccountId && HasDate;
}

/// <summary>
/// One month of the ledger: what was recorded against each account, and which accounts it is still missing.
/// </summary>
/// <param name="Snapshots">What was recorded, ordered by account type then name.</param>
/// <param name="MissingAccounts">
/// Accounts open during the month with no snapshot for it, in the same order. These are the gaps, and what
/// makes a month worth offering a way back into.
/// </param>
public record SnapshotLedgerMonth(
    ushort Month,
    IReadOnlyList<SnapshotLedgerViewModel> Snapshots,
    IReadOnlyList<AccountViewModel> MissingAccounts)
{
    public string MonthName => DateHelper.GetMonthDisplay(Month);
    public string MonthShortName => DateHelper.GetMonthShortDisplay(Month);

    /// <summary>The month a difference to last month is measured against. December, for January.</summary>
    public string PreviousMonthShortName => DateHelper.GetMonthShortDisplay(DateHelper.GetMonth(Month, false));

    /// <summary>
    /// Whether last month fell in the year before this one, which is what makes January's comparison need
    /// a year against it to be read correctly.
    /// </summary>
    public bool PreviousMonthIsLastYear => Month == DateHelper.MinMonth;

    public int RecordedCount => Snapshots.Count;
    public int ExpectedCount => Snapshots.Count + MissingAccounts.Count;

    /// <summary>Gaps that will still be chased, which is to say gaps on accounts still running.</summary>
    public int MissingOpenCount => MissingAccounts.Count(a => !a.IsClosed);

    /// <summary>
    /// Gaps on accounts that have since closed.
    /// </summary>
    /// <remarks>
    /// Never chased: the account has stopped, so nothing will ever ask for these again. They are still shown,
    /// and can still be filled in by hand, but they do not make a month incomplete.
    /// </remarks>
    public int MissingClosedCount => MissingAccounts.Count(a => a.IsClosed);

    /// <summary>No account was open during the month, so there was never anything to record for it.</summary>
    public bool HasNoAccounts => ExpectedCount == 0;

    /// <summary>
    /// Whether the month can still be filled in, closed accounts included.
    /// </summary>
    /// <remarks>
    /// Counts both kinds of gap, unlike the status below. A month can therefore read as complete and still
    /// offer a way in, which is deliberate: nothing is outstanding, but a closed account's month can still be
    /// recorded by anyone who wants the record whole.
    /// </remarks>
    public bool HasGaps => !HasNoAccounts && MissingAccounts.Count > 0;

    public bool IsComplete => !HasNoAccounts && MissingAccounts.Count == 0;

    /// <summary>Everything still running is recorded, and only closed accounts are missing.</summary>
    public bool IsCompleteApartFromClosed
        => !HasNoAccounts && MissingOpenCount == 0 && MissingClosedCount > 0;

    public bool IsPartlyRecorded => RecordedCount > 0 && MissingOpenCount > 0;

    public static SnapshotLedgerMonth Empty(ushort month) => new(month, [], []);
}

/// <summary>
/// One figure's movement against an earlier one, ready to render: how far it moved, which way, and whether
/// that direction is good news.
/// </summary>
/// <param name="Amount">
/// Signed, and positive where the figure rose. Null where there is no earlier figure to measure against,
/// which is not the same as a figure that did not move.
/// </param>
/// <param name="IsRiseAnImprovement">
/// False for a credit card, whose figure is what is owed, so a rise there is money going the wrong way.
/// </param>
/// <remarks>
/// Carries no colour. Which classes draw an improvement is the page's business, and a class name returned
/// from here would never reach the stylesheet: Tailwind generates utilities from the markup it scans, and it
/// does not scan C#.
/// </remarks>
public record SnapshotDifference(decimal? Amount, bool IsRiseAnImprovement)
{
    public bool HasComparison => Amount.HasValue;
    public bool HasChanged => Amount is not null and not 0;
    public bool HasRisen => Amount > 0;

    /// <summary>Only meaningful where the figure moved.</summary>
    public bool IsImprovement => HasRisen == IsRiseAnImprovement;

    /// <summary>Unsigned: the arrow carries the direction.</summary>
    public string AmountDisplay => Math.Abs(Amount ?? 0).ToString("C");

    /// <summary>A Bootstrap Icons class, which comes from the icon font rather than the Tailwind build.</summary>
    public string Icon => HasRisen ? "bi bi-arrow-up-right" : "bi bi-arrow-down-right";
}

/// <summary>
/// A year of the ledger. <paramref name="Months"/> runs newest first, which is the order the ledger itself
/// is read in.
/// </summary>
public record SnapshotLedgerYear(ushort Year, IReadOnlyList<SnapshotLedgerMonth> Months)
{
    /// <summary>
    /// The same months in calendar order, for navigation.
    /// </summary>
    /// <remarks>
    /// The two orders differ on purpose. A strip of twelve months is a calendar and reads January to
    /// December; the ledger below it is a record and reads newest first. Each is ordered for what it is.
    /// </remarks>
    public IReadOnlyList<SnapshotLedgerMonth> MonthsInCalendarOrder
        => Months.OrderBy(m => m.Month).ToList().AsReadOnly();

    public static SnapshotLedgerYear Empty(ushort year) => new(year, []);
}
/// <summary>
/// What is recorded, counted rather than read, so a destructive action can say what it would take.
/// </summary>
/// <param name="Years">Only years holding something, newest first.</param>
/// <param name="Accounts">
/// Every account holding something, with its own total. Never narrowed by a selection, since this is
/// what the selection is made from and its totals have to stay still while it is being made.
/// </param>
/// <param name="TotalSnapshots">The total within the current selection.</param>
public record SnapshotInventory(
    IReadOnlyList<SnapshotYearInventory> Years,
    IReadOnlyList<SnapshotAccountInventory> Accounts,
    int TotalSnapshots)
{
    public bool IsEmpty => TotalSnapshots == 0;

    public static SnapshotInventory Empty => new([], [], 0);
}

/// <summary>A year holding snapshots, and the months within it that hold them.</summary>
public record SnapshotYearInventory(ushort Year, IReadOnlyList<SnapshotMonthInventory> Months)
{
    public int Snapshots => Months.Sum(m => m.Snapshots);
}

/// <summary>A month holding snapshots.</summary>
public record SnapshotMonthInventory(ushort Month, int Snapshots)
{
    public string MonthName => DateHelper.GetMonthDisplay(Month);
}

/// <summary>An account holding snapshots, and how many.</summary>
public record SnapshotAccountInventory(
    string AccountId,
    string AccountName,
    AccountType AccountType,
    bool IsClosed,
    int Snapshots)
{
    public string AccountTypeDisplay => AccountType.ToDisplayName();
}