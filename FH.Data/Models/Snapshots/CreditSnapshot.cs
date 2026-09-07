using Microsoft.EntityFrameworkCore;

namespace FH.Data.Models.Snapshots;

[PrimaryKey(nameof(SnapshotYear), nameof(SnapshotMonth), nameof(AccountId))]
public class CreditSnapshot : SnapshotBase
{
    /// <summary>The amount owed/paid to pay off the credit card</summary>
    public decimal ClearingAmount { get; set; }
}