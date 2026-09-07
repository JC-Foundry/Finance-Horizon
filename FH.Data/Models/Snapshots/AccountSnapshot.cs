using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace FH.Data.Models.Snapshots;

[PrimaryKey(nameof(SnapshotYear), nameof(SnapshotMonth), nameof(AccountId))]
public class AccountSnapshot : SnapshotBase
{
    /// <summary>The balance amount in the finance account</summary>
    public decimal Balance { get; set; }
}