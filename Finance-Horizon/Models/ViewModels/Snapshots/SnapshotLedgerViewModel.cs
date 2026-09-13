using FH.Data.Enums;
using FH.Data.Models;
using FH.Data.Models.Snapshots;
using Finance_Horizon.Helpers;
using JC.Core.Extensions;

namespace Finance_Horizon.Models.ViewModels.Snapshots;

public class SnapshotLedgerViewModel
{
    public SnapshotType SnapshotType { get; }
    public string SnapshotTypeDisplay => SnapshotType.ToDisplayName();
    
    public ushort SnapshotYear { get; }
    public ushort SnapshotMonth { get; }
    public string MonthName => DateHelper.GetMonthDisplay(SnapshotMonth);
    
    public string AccountId { get; }
    public string AccountName { get; }
    public AccountType AccountType { get; }
    public string AccountTypeDisplay => AccountType.ToDisplayName();
    public bool IsAccountClosed { get; }
    public DateTime? AccountClosedDate { get; }
    public string? AccountClosedDateDisplay => AccountClosedDate?.ToLocalTime().ToString("d");
    
    public decimal Value { get; }
    public string ValueDisplay => Value.ToString("C");

    public decimal? DiffToLastMonth { get; private set; } = null;
    public decimal? DiffToLastYear { get; private set; } = null;

    /// <summary>
    /// Whether a rise in this figure is good news. A balance going up is. A credit card's clearing amount
    /// going up is more money owed, so it is not, and a difference on a credit row therefore reads the
    /// opposite way round to one on an account row.
    /// </summary>
    public bool IsRiseAnImprovement => SnapshotType != SnapshotType.Credit;

    public SnapshotDifference LastMonthChange => new(DiffToLastMonth, IsRiseAnImprovement);
    public SnapshotDifference LastYearChange => new(DiffToLastYear, IsRiseAnImprovement);
    
    public IReadOnlyList<SnapshotNote> Notes { get; set; } = [];

    private SnapshotLedgerViewModel(SnapshotBase snapshot, FinanceAccount account)
    {
        SnapshotYear = snapshot.SnapshotYear;
        SnapshotMonth = snapshot.SnapshotMonth;
        
        AccountId = account.Id;
        AccountName = account.Name;
        AccountType = account.AccountType;
        IsAccountClosed = account.IsDeleted;
        AccountClosedDate = account.DeletedUtc;
    }

    private void Set(IEnumerable<SnapshotNote>? notes, decimal value, decimal? lastMonthValue, decimal? lastYearValue)
    {
        DiffToLastMonth = lastMonthValue.HasValue
            ? Math.Round(value - lastMonthValue.Value, 2)
            : null;
        DiffToLastYear = lastYearValue.HasValue
            ? Math.Round(value - lastYearValue.Value, 2)
            : null;
        
        if(notes != null)
            Notes = notes.ToList().AsReadOnly();
    }

    public SnapshotLedgerViewModel(AccountSnapshot snapshot, FinanceAccount account, 
        decimal? lastMonthValue, decimal? lastYearValue) 
        : this(snapshot, account)
    {
        SnapshotType = SnapshotType.Account;
        Value = snapshot.Balance;
        Set(snapshot.Notes, snapshot.Balance, lastMonthValue, lastYearValue);
    }

    public SnapshotLedgerViewModel(CreditSnapshot snapshot, FinanceAccount account, 
        decimal? lastMonthValue, decimal? lastYearValue) 
        : this(snapshot, account)
    {
        SnapshotType = SnapshotType.Credit;
        Value = snapshot.ClearingAmount;
        Set(snapshot.Notes, snapshot.ClearingAmount, lastMonthValue, lastYearValue);
    }
}