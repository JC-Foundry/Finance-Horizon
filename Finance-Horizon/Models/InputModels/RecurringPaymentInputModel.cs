using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using FH.Data.Enums;
using FH.Data.Models;
#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.

namespace Finance_Horizon.Models.InputModels;

public class RecurringPaymentInputModel
{
    [Required]
    [MaxLength(100)]
    [DisplayName("Name")]
    public string Name { get; set; }
    
    [MaxLength(10240)]
    [DisplayName("Description (optional)")]
    public string? Description { get; set; }
    
    [DisplayName("Payment Occurrence")]
    public PaymentOccurrence Occurrence { get; set; }
    
    [MaxLength(36)]
    [DisplayName("Account (optional)")]
    public string? AccountId { get; set; }
    
    [DisplayName("Payment Amount per Occurrence")]
    public decimal? Amount { get; set; }

    public RecurringPaymentInputModel()
    {
    }

    public RecurringPaymentInputModel(RecurringPayment rp)
    {
        Name = rp.Name;
        Description = rp.Description;
        Occurrence = rp.Occurrence;
        AccountId = rp.AccountId;
    }

    public void Fill(RecurringPayment rp)
    {
        rp.Name = Name;
        rp.Description = Description;
        rp.Occurrence = Occurrence;
        rp.AccountId = AccountId;
    }
}