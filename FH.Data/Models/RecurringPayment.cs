using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using FH.Data.Enums;
using JC.Core.Models.Auditing;

namespace FH.Data.Models;

public class RecurringPayment : AuditModel
{
    [Key]
    [MaxLength(36)]
    public string Id { get; private set; } = Guid.NewGuid().ToString();
    
    [Required]
    [MaxLength(100)]
    public string Name { get; set; }
    
    [MaxLength(10240)]
    public string? Description { get; set; }
    
    public PaymentOccurence Occurence { get; set; }
    
    [MaxLength(36)]
    public string? AccountId { get; set; }
    [ForeignKey(nameof(AccountId))]
    public FinanceAccount? Account { get; set; }
}