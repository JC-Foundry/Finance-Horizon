using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using JC.Core.Models.Auditing;
using Microsoft.EntityFrameworkCore;
#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.

namespace FH.Data.Models;

public class RecurringPaymentRate : AuditModel
{
    [Key]
    [MaxLength(36)]
    public string Id { get; private set; } = Guid.NewGuid().ToString();
    
    [Required]
    [MaxLength(36)]
    public string RecurringPaymentId { get; set; }
    [ForeignKey(nameof(RecurringPaymentId))]
    public RecurringPayment RecurringPayment { get; set; }
    
    [Precision(18, 2)]
    public decimal Amount { get; set; }
    
    [Required]
    public DateTime EffectiveFrom { get; private set; } = 
        new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, DateTime.UtcNow.Day, 
            0, 0, 0, 0, DateTimeKind.Utc);
    public DateTime? EffectiveTo { get; private set; }

    public void StartRate(DateTime? effectiveFrom = null)
    {
        var date = effectiveFrom ?? DateTime.UtcNow;
        EffectiveFrom = new DateTime(date.Year, date.Month, date.Day, 0, 0, 0, 0, date.Kind);
    }
    
    public void EndRate(DateTime? effectiveTo = null)
    {
        var date = effectiveTo ?? DateTime.UtcNow;
        EffectiveTo = new DateTime(date.Year, date.Month, date.Day, 23, 59, 59, 0, date.Kind);
    }
    
    public void ReOpen()
    {
        EffectiveTo = null;
    }
    
    public RecurringPaymentRate()
    {
    }

    public RecurringPaymentRate(RecurringPayment rp)
    {
        RecurringPaymentId = rp.Id;
    }
}