using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using FH.Data.Abstractions;
using FH.Data.Enums;
using JC.Core.Models.Auditing;
#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.

namespace FH.Data.Models;

public class RecurringPayment : AuditModel, IOwnership
{
    [Key]
    [MaxLength(36)]
    public string Id { get; private set; } = Guid.NewGuid().ToString();
    
    [Required]
    [MaxLength(NameMaxLength)]
    public string Name { get; set; }
    public const int NameMaxLength = 100;
    
    [MaxLength(DescriptionMaxLength)]
    public string? Description { get; set; }
    public const int DescriptionMaxLength = 10240;
    
    public PaymentOccurrence Occurrence { get; set; }
    
    [MaxLength(36)]
    public string? AccountId { get; set; }
    [ForeignKey(nameof(AccountId))]
    public FinanceAccount? Account { get; set; }
    
    [Required]
    [MaxLength(255)]
    public string OwnerId { get; set; }

    public RecurringPayment()
    {
    }

    public RecurringPayment(string ownerId)
    {
        OwnerId = ownerId;
    }
}