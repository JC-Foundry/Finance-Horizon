using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using JC.Core.Models.Auditing;
#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.

namespace FH.Data.Models.Snapshots;

public class SnapshotNote : AuditModel
{
    [Key]
    [MaxLength(36)]
    public string Id { get; private set; } = Guid.NewGuid().ToString();
    
    //FK to Snapshot (no nav, as can link to either Account or Credit snapshots):
    [Range(2010, 3000)]
    public ushort SnapshotYear { get; private set; }
    
    [Range(1, 12)]
    public ushort SnapshotMonth { get; private set; }
    
    [Required]
    [MaxLength(36)]
    public string AccountId { get; set; }
    [ForeignKey(nameof(AccountId))]
    public FinanceAccount Account { get; set; }
    
    [Required]
    [MaxLength(10240)]
    public string Note { get; set; }
}