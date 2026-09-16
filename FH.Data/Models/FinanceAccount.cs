using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using FH.Data.Abstractions;
using FH.Data.Enums;
using JC.Core.Models.Auditing;
#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.

namespace FH.Data.Models;

public class FinanceAccount : AuditModel, IOwnership
{
    [Key]
    [MaxLength(36)]
    public string Id { get; private set; } = Guid.NewGuid().ToString();
    
    [Required]
    [MaxLength(100)]
    public string Name { get; set; }
    
    [MaxLength(10240)]
    public string? Description { get; set; }
    
    public AccountType AccountType { get; set; }
    
    public DateTime? DateOpened { get; set; }
    
    [Required]
    [MaxLength(255)]
    public string OwnerId { get; set; }

    public FinanceAccount()
    {
    }

    public FinanceAccount(string ownerId)
    {
        OwnerId = ownerId;
    }
}