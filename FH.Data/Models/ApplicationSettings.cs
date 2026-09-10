using System.ComponentModel.DataAnnotations;
using FH.Data.Abstractions;
using JC.Core.Models.Auditing;
#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.

namespace FH.Data.Models;

public class ApplicationSettings : AuditModel, IOwnership
{
    [Key]
    [MaxLength(255)]
    public string OwnerId { get; set; }

    /// <summary>
    /// This is the day of the month when the application will notify/call for this month's snapshot.
    /// </summary>
    [Range(1, 31)]
    public ushort SnapshotDay { get; set; } = 31;
    
    /// <summary>
    /// Whether the application offsets the snapshot month to the previous month.
    /// Set true when your snapshot day in the month means recording the previous month's snapshot.
    /// Set false when your snapshot day in the month means recording the current month's snapshot.
    /// </summary>
    public bool OffsetSnapshotMonth { get; set; } = false;

    /// <summary>
    /// Whether the application will send out email notifications for this month's snapshot.
    /// </summary>
    public bool EmailNotificationsEnabled { get; set; } = true;

    /// <summary>
    /// Whether the snapshots are recorded after the user's pay day, meaning their snapshots
    /// will contain their pay balance at the end of the month.
    /// E.g. debit account snapshot would include the user's pay,
    /// rather than the value before being paid or after they have spent their pay.
    /// </summary>
    public bool RecordAfterPayDay { get; set; } = true;

    public ApplicationSettings()
    {
    }

    public ApplicationSettings(string ownerId)
    {
        OwnerId = ownerId;
    }
}