using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using JC.Core.Models.Auditing;

namespace FH.Data.Models.Snapshots;

public class SnapshotBase : AuditModel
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