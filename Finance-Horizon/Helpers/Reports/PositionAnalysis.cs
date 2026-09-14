using FH.Data.Enums;
using Finance_Horizon.Models.Reports;

namespace Finance_Horizon.Helpers.Reports;

/// <summary>
/// Operations over where accounts stand, shared by every report read from snapshots.
/// </summary>
/// <remarks>
/// Pure: data in and data out, with no database and no request behind them, so a calculation is written once however
/// many reports use it, and the Dashboard can use the same ones. Operations over a series whatever it was read from sit
/// in <see cref="SeriesAnalysis"/>.
/// </remarks>
public static class PositionAnalysis
{
    /// <summary>A type's open accounts, in the order every account list uses.</summary>
    /// <remarks>Closed accounts are left out, as every report leaves them out.</remarks>
    public static IReadOnlyList<PositionAccount> OpenAccounts(PositionsData data, AccountType type)
        => data.Accounts
            .Where(a => a.AccountType == type && !a.IsClosed)
            .ToList()
            .AsReadOnly();

    /// <summary>
    /// A type's open accounts, narrowed to the chosen ones of that type where any were chosen.
    /// </summary>
    /// <remarks>
    /// One list of chosen accounts serves every chart in a report, so ids belonging to another type are passed over
    /// rather than emptying this type's selection.
    /// </remarks>
    public static IReadOnlyList<PositionAccount> SelectAccounts(PositionsData data, AccountType type,
        IReadOnlyCollection<string> chosenIds)
    {
        var open = OpenAccounts(data, type);
        var chosen = open.Where(a => chosenIds.Contains(a.Id)).ToList();

        return chosen.Count == 0 ? open : chosen.AsReadOnly();
    }

    /// <summary>
    /// Each month's recorded figures across the accounts, added up.
    /// </summary>
    /// <remarks>
    /// A month missing one account's snapshot still has a total, lower by that account's figure: reports show the data
    /// as it stands, and a missing snapshot is the user's to record. A month is only absent where none of the accounts
    /// was recorded for it.
    /// <para>
    /// An account counts from its first recorded snapshot, so one added without its history is not counted as missing
    /// from every month before it.
    /// </para>
    /// </remarks>
    public static TypeTotal Total(IReadOnlyList<PositionAccount> accounts)
    {
        var starts = new List<AccountStart>();
        foreach (var account in accounts)
            if (account.Snapshots.FirstMonth is { } first)
                starts.Add(new AccountStart(account.Id, account.Name, first));

        var totals = new List<KeyValuePair<DateTime, decimal>>();
        var coverage = new Dictionary<DateTime, TotalCoverage>();

        foreach (var month in accounts.SelectMany(a => a.Snapshots.Months).Distinct().Order())
        {
            var recorded = 0;
            var total = 0m;

            foreach (var account in accounts)
            {
                if (!account.Snapshots.TryGetValue(month, out var value))
                    continue;

                recorded++;
                total += value;
            }

            totals.Add(new KeyValuePair<DateTime, decimal>(month, total));
            coverage[month] = new TotalCoverage(recorded, starts.Count(s => s.Month <= month));
        }

        return new TypeTotal(new MonthlySeries(totals), coverage.AsReadOnly(), starts.AsReadOnly());
    }

    /// <summary>The notes recorded against the accounts for a month, each with its account's name.</summary>
    public static IReadOnlyList<ReportNote> NotesAt(IEnumerable<PositionAccount> accounts, DateTime month)
        => accounts
            .SelectMany(a => a.Notes.TryGetValue(month, out var notes)
                ? notes.Select(text => new ReportNote(a.Name, text))
                : Enumerable.Empty<ReportNote>())
            .ToList()
            .AsReadOnly();
}
