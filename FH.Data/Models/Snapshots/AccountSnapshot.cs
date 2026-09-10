using Microsoft.EntityFrameworkCore;

namespace FH.Data.Models.Snapshots;

[PrimaryKey(nameof(SnapshotYear), nameof(SnapshotMonth), nameof(AccountId))]
public class AccountSnapshot : SnapshotBase
{
    /// <summary>The balance amount in the finance account</summary>
    [Precision(18, 2)]
    public decimal Balance { get; set; }

    public AccountSnapshot() : base()
    {
    }

    public AccountSnapshot(string ownerId) : base(ownerId)
    {
    }
}