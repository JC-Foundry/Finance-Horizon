using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using JC.Core.Models.Auditing;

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
    
    public decimal Amount { get; set; }
    
    [Required]
    public DateTime EffectiveFrom { get; private set; } = DateTime.UtcNow;
    public DateTime? EffectiveTo { get; private set; }
    
    public void StartRate()
        => EffectiveFrom = DateTime.UtcNow;
    
    public void EndRate()
        => EffectiveTo = DateTime.UtcNow;
}