using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using FH.Data.Helpers;
using JC.Core.Models.Auditing;

#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.

namespace FH.Data.Models.Snapshots;

public class SnapshotNote : AuditModel
{
    [Key]
    [MaxLength(36)]
    public string Id { get; private set; } = Guid.NewGuid().ToString();
    
    //FK to Snapshot (no nav, as can link to either Account or Credit snapshots):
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
    [MaxLength(10240)]
    public string Note { get; set; }

    public SnapshotNote()
    {
    }

    public SnapshotNote(string accountId, ushort year, ushort month, string text)
    {
        if(string.IsNullOrWhiteSpace(accountId))
            throw new ArgumentException("AccountId cannot be null or whitespace", nameof(accountId));
        
        if(year is < DateHelper.MinYear or > DateHelper.MaxYear)
            throw new ArgumentOutOfRangeException(nameof(year), "Year must be between 2010 and 3000");
        
        if(month is < DateHelper.MinMonth or > DateHelper.MaxMonth)
            throw new ArgumentOutOfRangeException(nameof(month), "Month must be between 1 and 12");
        
        if(string.IsNullOrWhiteSpace(text))
            throw new ArgumentException("Note cannot be null or whitespace", nameof(text));
        
        AccountId = accountId;
        SnapshotYear = year;
        SnapshotMonth = month;
        Note = text;
    }
}
