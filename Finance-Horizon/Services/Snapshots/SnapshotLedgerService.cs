using FH.Data.Enums;
using FH.Data.Helpers;
using FH.Data.Models;
using FH.Data.Models.Snapshots;
using Finance_Horizon.Models;
using Finance_Horizon.Models.ViewModels;
using Finance_Horizon.Models.ViewModels.Snapshots;
using Finance_Horizon.Pages.Reports;
using JC.Core.Services.DataRepositories;
using Microsoft.EntityFrameworkCore;

namespace Finance_Horizon.Services.Snapshots;

public class SnapshotLedgerService
{
    private readonly IRepositoryManager _repos;
    private readonly ILogger<SnapshotLedgerService> _logger;
    private readonly SnapshotQueryService _queryService;
    private readonly AccountsService _accounts;
    private readonly SnapshotRecordCache _recordCache;
    private readonly AppSettingsService _settings;

    public SnapshotLedgerService(IRepositoryManager repos,
        ILogger<SnapshotLedgerService> logger,
        SnapshotQueryService queryService,
        AccountsService accounts,
        SnapshotRecordCache recordCache,
        AppSettingsService settings)
    {
        _repos = repos;
        _logger = logger;
        _queryService = queryService;
        _accounts = accounts;
        _recordCache = recordCache;
        _settings = settings;
    }

    public async Task<SnapshotLedgerYear> GetSnapshotLedgerForYear(ushort year)
    {
        //Pass null account ids to get all snapshots, regardless of accounts
        var accountSnapshots =
            await _queryService.GetSnapshotsForPeriod<AccountSnapshot>(year, true, true, null);
        await _queryService.LoadNotes(accountSnapshots);

        var creditSnapshots =
            await _queryService.GetSnapshotsForPeriod<CreditSnapshot>(year, true, true, null);
        await _queryService.LoadNotes(creditSnapshots);

        var lastYear = (ushort)(year - 1);
        List<AccountSnapshot>? lastYearAccountSnapshots = null;
        List<CreditSnapshot>? lastYearCreditSnapshots = null;
        if (lastYear >= DateHelper.MinYear)
        {
            lastYearAccountSnapshots =
                new List<AccountSnapshot>(await _queryService.GetSnapshotsForPeriod<AccountSnapshot>(lastYear, true, true, null));
            lastYearCreditSnapshots =
                new List<CreditSnapshot>(await _queryService.GetSnapshotsForPeriod<CreditSnapshot>(lastYear, true, true, null));
        }

        //Every account the year could ask about, narrowed to each month below rather than queried twelve times.
        //Already ordered by type then name, so the gaps come out in the same order as the rows they sit under.
        var yearAccounts = await _accounts.GetFinanceAccountEntitiesOpenDuringYear(year);

        //The rule that settles which of those each month asks about turns on the snapshot window, so the
        //settings are read once here rather than per month
        var snapshotSettings = await _settings.GetSnapshotSettings();

        var months = new List<SnapshotLedgerMonth>();
        for (ushort i = DateHelper.MinMonth; i <= DateHelper.MaxMonth; i++)
        {
            var accounts = accountSnapshots
                .Where(s => s.SnapshotMonth == i)
                .Select(s => ConvertToViewModel(s, accountSnapshots, lastYearAccountSnapshots))
                .ToList();
            var credits = creditSnapshots
                .Where(cs => cs.SnapshotMonth == i)
                .Select(cs => ConvertToViewModel(cs, creditSnapshots, lastYearCreditSnapshots))
                .ToList();

            //An account is only ever looked for in its own type's table, so one set covers both
            var recordedIds = accounts.Select(v => v.AccountId)
                .Concat(credits.Select(v => v.AccountId))
                .ToHashSet();

            //A closed account is measured against the month the application was asking for when it closed,
            //not the calendar month the closure fell in
            var missing = yearAccounts
                .Where(a => AccountsService.IsAskedAbout(a, year, i, snapshotSettings)
                            && !recordedIds.Contains(a.Id))
                .Select(a => new AccountViewModel(a))
                .ToList()
                .AsReadOnly();

            //Every snapshot in a month shares its year and month, so the rows are ordered here, the same way
            //accounts are listed everywhere else
            months.Add(new SnapshotLedgerMonth(i,
                accounts.Concat(credits)
                    .OrderBy(v => v.AccountType)
                    .ThenBy(v => v.AccountName)
                    .ToList()
                    .AsReadOnly(),
                missing));
        }

        return new SnapshotLedgerYear(year, months
            .OrderByDescending(m => m.Month)
            .ToList()
            .AsReadOnly());
    }

    private SnapshotLedgerViewModel ConvertToViewModel<T>(T s, IReadOnlyList<T> snapshots, List<T>? previousSnapshots)
        where T : SnapshotBase
    {
        var lastMonth = DateHelper.GetMonth(s.SnapshotMonth, false);
        var lastMonthDec = lastMonth == DateHelper.MaxMonth;

        var previousMonth = lastMonthDec
            //Crossed to previous year, so last month is last year's december
            ? previousSnapshots?.FirstOrDefault(ps => ps.AccountId == s.AccountId && ps.SnapshotMonth == lastMonth)
            //Same year, so last month is searched on current years snapshot list
            : snapshots.FirstOrDefault(ps => ps.AccountId == s.AccountId && ps.SnapshotMonth == lastMonth);
        var previousYear = previousSnapshots?
            .FirstOrDefault(ps => ps.AccountId == s.AccountId
                                  && ps.SnapshotMonth == s.SnapshotMonth);

        //Loaded with every snapshot, closed accounts included, since closing an account keeps its row. Only a
        //query made without including the account could leave this empty.
        if (s.Account is null)
            throw new InvalidOperationException("Account not found.");

        return s switch
        {
            AccountSnapshot accountSnapshot =>
                new SnapshotLedgerViewModel(accountSnapshot, s.Account, previousMonth?.Value, previousYear?.Value),
            CreditSnapshot creditSnapshot =>
                new SnapshotLedgerViewModel(creditSnapshot, s.Account, previousMonth?.Value, previousYear?.Value),
            _ => throw new InvalidOperationException("Unknown snapshot type")
        };
    }


    #region Management

    /// <summary>
    /// Clears a month, for one account or for every account.
    /// </summary>
    /// <param name="year">The year of the snapshot(s) to clear.</param>
    /// <param name="month">The month of the snapshot(s) to clear.</param>
    /// <param name="accountId">One account, or null for every account.</param>
    /// <returns>How many snapshots were cleared, which may be none, or null where clearing failed.</returns>
    public async Task<int?> TryClearSnapshotMonth(ushort year, ushort month, string? accountId = null)
    {
        if (year is < DateHelper.MinYear or > DateHelper.MaxYear
            || month is < DateHelper.MinMonth or > DateHelper.MaxMonth)
            return null;

        // Year and month together. Comparing the month number against today's on its own would refuse
        // October, November and December of every past year for most of the calendar.
        var today = DateTime.Now;
        if (new DateTime(year, month, 1) > new DateTime(today.Year, today.Month, 1))
            return null;

        var accountIds = AccountFilter(accountId);
        var accountSnapshots =
            await _queryService.GetSnapshotsForPeriod<AccountSnapshot>(year, month, false, false, accountIds);
        var creditSnapshots =
            await _queryService.GetSnapshotsForPeriod<CreditSnapshot>(year, month, false, false, accountIds);

        return await TryClearSnapshots(accountSnapshots, creditSnapshots,
            $"{DateHelper.GetMonthDisplay(month)} {year}", accountId);
    }

    /// <summary>
    /// Clears a year, for one account or for every account.
    /// </summary>
    /// <param name="year">The year of the snapshot(s) to clear.</param>
    /// <param name="accountId">One account, or null for every account.</param>
    /// <returns>How many snapshots were cleared, which may be none, or null where clearing failed.</returns>
    public async Task<int?> TryClearSnapshotYear(ushort year, string? accountId = null)
    {
        if (year is < DateHelper.MinYear or > DateHelper.MaxYear)
            return null;

        var accountIds = AccountFilter(accountId);
        var accountSnapshots =
            await _queryService.GetSnapshotsForPeriod<AccountSnapshot>(year, false, false, accountIds);
        var creditSnapshots =
            await _queryService.GetSnapshotsForPeriod<CreditSnapshot>(year, false, false, accountIds);

        return await TryClearSnapshots(accountSnapshots, creditSnapshots, year.ToString(), accountId);
    }

    /// <summary>
    /// Clears everything ever recorded, for one account or for every account.
    /// </summary>
    /// <param name="accountId">One account, or null for every account.</param>
    /// <returns>How many snapshots were cleared, which may be none, or null where clearing failed.</returns>
    public async Task<int?> TryClearAllSnapshots(string? accountId = null)
    {
        var key = string.IsNullOrWhiteSpace(accountId) ? null : SnapshotKey.AccountFilter(accountId);

        var accountSnapshots = await _queryService.QueryAccountSnapshots(key, false, false).ToListAsync();
        var creditSnapshots = await _queryService.QueryCreditSnapshots(key, false, false).ToListAsync();

        return await TryClearSnapshots(accountSnapshots, creditSnapshots, "all time", accountId);
    }

    // Null means every account, which is how the query service already reads it, so one account and all
    // accounts go down the same path rather than needing a query shape of their own.
    private static List<string>? AccountFilter(string? accountId)
        => string.IsNullOrWhiteSpace(accountId) ? null : [accountId];

    private async Task<int?> TryClearSnapshots(IReadOnlyList<AccountSnapshot> accountSnapshots,
        IReadOnlyList<CreditSnapshot> creditSnapshots,
        string scope,
        string? accountId)
    {
        // Both together, never either alone: an account is a debit or savings account or a credit card and
        // never both, so for a single account one of these two is always empty by definition, and testing
        // them separately would abandon a clearance with rows waiting in the other.
        if (accountSnapshots.Count == 0 && creditSnapshots.Count == 0)
            return 0;

        // A note hangs off the same three columns as its snapshot rather than off a relationship, so nothing
        // cascades. Loaded onto the snapshots being cleared and taken with them: left behind, they would
        // reattach to whatever is recorded for that month next.
        await _queryService.LoadNotes(accountSnapshots);
        await _queryService.LoadNotes(creditSnapshots);

        // Safe on an empty list: the selector is never reached, which is the only case where Notes is unset.
        var notes = accountSnapshots.SelectMany(s => s.Notes)
            .Concat(creditSnapshots.SelectMany(s => s.Notes))
            .ToList();

        var cleared = accountSnapshots.Count + creditSnapshots.Count;

        await _repos.BeginTransactionAsync();
        try
        {
            //Hard deletion is used because soft delete would prevent new/updated snapshots from being created.
            //If an update needs to be made, they need to use the update method per snapshot per account.
            //This is the most destructive action in the application.

            if(accountSnapshots.Count != 0)
                await _repos.GetRepository<AccountSnapshot>()
                    .DeleteRangeAsync(accountSnapshots, saveNow: false);

            if(creditSnapshots.Count != 0)
                await _repos.GetRepository<CreditSnapshot>()
                    .DeleteRangeAsync(creditSnapshots, saveNow: false);

            if (notes.Count != 0)
                await _repos.GetRepository<SnapshotNote>()
                    .DeleteRangeAsync(notes, saveNow: false);

            await _repos.CommitTransactionAsync();
        }
        catch (Exception ex)
        {
            await _repos.RollbackTransactionAsync();
            _logger.LogError(ex, "Unable to clear {Scope} for account {AccountId}: {SnapshotCount} snapshots " +
                                 "and {NoteCount} notes.", scope, accountId ?? "all", cleared, notes.Count);
            return null;
        }

        // Which accounts still owe a snapshot for the open window has just changed. Without this the cache
        // goes on saying they are recorded until it expires, and the user cannot record again what they
        // have only just cleared.
        _recordCache.Invalidate();

        _logger.LogInformation("Cleared {Scope} for account {AccountId}: {SnapshotCount} snapshots and " +
                               "{NoteCount} notes.", scope, accountId ?? "all", cleared, notes.Count);
        return cleared;
    }

    #endregion


    #region Inventory

    /// <summary>
    /// What is recorded, counted rather than read, so a destructive action can state what it would take.
    /// </summary>
    /// <param name="accountId">Narrows the years and the total to one account. The account list never narrows.</param>
    public async Task<SnapshotInventory> GetSnapshotInventory(string? accountId = null)
    {
        var facts = await GetSnapshotFacts();

        var accounts = facts
            .GroupBy(f => f.AccountId)
            .Select(g => new SnapshotAccountInventory(g.Key, g.First().AccountName, g.First().AccountType,
                g.First().IsClosed, g.Count()))
            .OrderBy(a => a.AccountType)
            .ThenBy(a => a.AccountName)
            .ToList()
            .AsReadOnly();

        var scoped = string.IsNullOrWhiteSpace(accountId)
            ? facts
            : facts.Where(f => f.AccountId == accountId).ToList();

        var years = scoped
            .GroupBy(f => f.Year)
            .Select(y => new SnapshotYearInventory(y.Key, y
                .GroupBy(f => f.Month)
                .Select(m => new SnapshotMonthInventory(m.Key, m.Count()))
                .OrderByDescending(m => m.Month)
                .ToList()
                .AsReadOnly()))
            .OrderByDescending(y => y.Year)
            .ToList()
            .AsReadOnly();

        return new SnapshotInventory(years, accounts, scoped.Count);
    }

    private sealed record SnapshotFact(ushort Year, ushort Month, string AccountId, string AccountName,
        AccountType AccountType, bool IsClosed);

    // Counted rather than loaded: the page needs totals per year, per month and per account, and a
    // projection of three columns and the account's own details answers all three from one pass per table.
    private async Task<List<SnapshotFact>> GetSnapshotFacts()
    {
        var accountFacts = await FactsFrom(_queryService.QueryAccountSnapshots(null, true, false));
        var creditFacts = await FactsFrom(_queryService.QueryCreditSnapshots(null, true, false));

        return accountFacts.Concat(creditFacts).ToList();
    }

    private static async Task<List<SnapshotFact>> FactsFrom<T>(IQueryable<T> query) where T : SnapshotBase
        => (await query
                .Select(s => new
                {
                    s.SnapshotYear,
                    s.SnapshotMonth,
                    s.AccountId,
                    s.Account.Name,
                    s.Account.AccountType,
                    s.Account.IsDeleted
                })
                .ToListAsync())
            .Select(r => new SnapshotFact(r.SnapshotYear, r.SnapshotMonth, r.AccountId, r.Name,
                r.AccountType, r.IsDeleted))
            .ToList();

    #endregion
}
