using FH.Data.Models.Snapshots;
using Finance_Horizon.Helpers;
using Finance_Horizon.Models;
using Finance_Horizon.Models.ViewModels.Snapshots;

namespace Finance_Horizon.Services.Snapshots;

public class SnapshotLedgerService
{
    private readonly SnapshotQueryService _queryService;

    public SnapshotLedgerService(SnapshotQueryService queryService)
    {
        _queryService = queryService;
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

            if (accounts.Count == 0 && credits.Count == 0)
            {
                months.Add(SnapshotLedgerMonth.Empty(i));
                continue;
            }

            //Every snapshot in a month shares its year and month, so the rows are ordered here, the same way
            //accounts are listed everywhere else
            months.Add(new SnapshotLedgerMonth(i, accounts.Concat(credits)
                .OrderBy(v => v.AccountType)
                .ThenBy(v => v.AccountName)
                .ToList()
                .AsReadOnly()));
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
}
