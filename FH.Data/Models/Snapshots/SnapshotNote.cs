using System.ComponentModel.DataAnnotations;
using JC.Core.Models.Auditing;

namespace FH.Data.Models.Snapshots;

public class SnapshotNote : AuditModel
{
    [Key]
    [MaxLength(36)]
    public string Id { get; private set; } = Guid.NewGuid().ToString();
    
    [Required]
    [MaxLength(36)]
    public string SnapshotId { get; set; }
    //No FK Nav as it can link to either Account or Credit snapshots
    
    [Required]
    [MaxLength(10240)]
    public string Note { get; set; }
}