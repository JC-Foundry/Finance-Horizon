using FH.Data.Enums;
using FH.Data.Models.Snapshots;
using Finance_Horizon.Models.Reports;
using Finance_Horizon.Services.Snapshots;
using JC.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Finance_Horizon.Services.Reports;

/// <summary>
/// Where every account stands, month by month, for reports to read.
/// </summary>
public class PositionsCache : ReportBaseCache<PositionsData>
{
    private readonly AccountsService _accounts;
    private readonly SnapshotQueryService _snapshots;
    private readonly AppSettingsService _settings;

    public PositionsCache(IMemoryCache cache,
        IUserInfo userInfo,
        AccountsService accounts,
        SnapshotQueryService snapshots,
        AppSettingsService settings)
        : base(cache, userInfo)
    {
        _accounts = accounts;
        _snapshots = snapshots;
        _settings = settings;
    }

    protected override string DataName => "Positions";

    protected override async Task<PositionsData> Load()
    {
        var accounts = await _accounts.GetFinanceAccountEntitiesIncludingClosed();
        var settings = await _settings.GetSnapshotSettings();

        // The month and the figure are all a report reads, so neither table is loaded whole
        var balances = (await _snapshots.QueryAccountSnapshots(null, true, false)
                .Select(s => new { s.AccountId, s.SnapshotYear, s.SnapshotMonth, Value = s.Balance })
                .ToListAsync())
            .ToLookup(s => s.AccountId);

        var clearingAmounts = (await _snapshots.QueryCreditSnapshots(null, true, false)
                .Select(s => new { s.AccountId, s.SnapshotYear, s.SnapshotMonth, Value = s.ClearingAmount })
                .ToListAsync())
            .ToLookup(s => s.AccountId);

        // Reached through the user's own account ids, since notes carry no ownership filter of their own
        var notes = (await _snapshots.GetNotesForAccounts(accounts.Select(a => a.Id)))
            .ToLookup(n => n.AccountId);

        // An account is only ever looked for in its own type's table, as the ledger does
        var positions = accounts
            .Select(a => new PositionAccount(a.Id, a.Name, a.AccountType, a.IsDeleted, a.DeletedUtc,
                new MonthlySeries((a.AccountType.IsCredit() ? clearingAmounts[a.Id] : balances[a.Id])
                    .Select(s => new KeyValuePair<DateTime, decimal>(
                        new DateTime(s.SnapshotYear, s.SnapshotMonth, 1), s.Value))),
                NotesByMonth(notes[a.Id])))
            .ToList()
            .AsReadOnly();

        return new PositionsData(positions, settings);
    }

    // Grouping keeps the query's order, so each month's notes stay oldest first
    private static IReadOnlyDictionary<DateTime, IReadOnlyList<string>> NotesByMonth(IEnumerable<SnapshotNote> notes)
        => notes
            .GroupBy(n => new DateTime(n.SnapshotYear, n.SnapshotMonth, 1))
            .ToDictionary(g => g.Key, IReadOnlyList<string> (g) => g.Select(n => n.Note).ToList().AsReadOnly())
            .AsReadOnly();
}
