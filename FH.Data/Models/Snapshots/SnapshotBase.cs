using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using FH.Data.Abstractions;
using FH.Data.Helpers;
using JC.Core.Models.Auditing;

#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.

namespace FH.Data.Models.Snapshots;

public class SnapshotBase : AuditModel, IOwnership
{
    [Range(DateHelper.MinYear, DateHelper.MaxYear)]
    public ushort SnapshotYear { get; private set; }
    
    [Range(DateHelper.MinMonth, DateHelper.MaxMonth)]
    public ushort SnapshotMonth { get; private set; }
    
    [Required]
    [MaxLength(36)]
    public string AccountId { get; set; }
    [ForeignKey(nameof(AccountId))]
    public FinanceAccount Account { get; set; }
    
    [Required]
    [MaxLength(255)]
    public string OwnerId { get; set; }
    
    public ICollection<SnapshotNote> Notes { get; set; }

    [NotMapped]
    public virtual decimal Value { get; }

    public SnapshotBase()
    {
    }

    public SnapshotBase(string ownerId)
    {
        OwnerId = ownerId;
    }
    

    public void SetDate(ushort year, ushort month)
    {
        if(year is < DateHelper.MinYear or > DateHelper.MaxYear)
            throw new ArgumentOutOfRangeException(nameof(year));
        if(month is < DateHelper.MinMonth or > DateHelper.MaxMonth)
            throw new ArgumentOutOfRangeException(nameof(month));
        
        SnapshotYear = year;
        SnapshotMonth = month;
    }
}
