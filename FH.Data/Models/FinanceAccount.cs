using System.ComponentModel.DataAnnotations;
using FH.Data.Enums;
using JC.Core.Models.Auditing;

namespace FH.Data.Models;

public class FinanceAccount : AuditModel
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
}