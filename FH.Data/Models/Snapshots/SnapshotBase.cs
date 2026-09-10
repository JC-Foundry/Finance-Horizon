using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using FH.Data.Abstractions;
using JC.Core.Models.Auditing;
#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.

namespace FH.Data.Models.Snapshots;

public class SnapshotBase : AuditModel, IOwnership
{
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
    [MaxLength(255)]
    public string OwnerId { get; set; }
    
    public ICollection<SnapshotNote> Notes { get; set; }

    public SnapshotBase()
    {
    }

    public SnapshotBase(string ownerId)
    {
        OwnerId = ownerId;
    }
    

    public void SetDate(ushort year, ushort month)
    {
        if(year is < 2010 or > 3000)
            throw new ArgumentOutOfRangeException(nameof(year));
        if(month is < 1 or > 12)
            throw new ArgumentOutOfRangeException(nameof(month));
        
        SnapshotYear = year;
        SnapshotMonth = month;
    }
    
    public void SetDate(DateTime date)
    {
        SetDate((ushort)date.Year, (ushort)date.Month);
    }
    
    public void SetDate()
        //Deliberately not using DateTime.UtcNow, to avoid any potential timezone issues
        //1am in UTC+2 could give previous month in UTC:
        //e.g. 1am 01/02/2027 (UTC+2), stored in UTC = 31/01/2027 => 01 and 2027, not 02 and 2027
        => SetDate(DateTime.Now);
}