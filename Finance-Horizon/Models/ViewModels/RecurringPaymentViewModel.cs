using FH.Data.Enums;
using FH.Data.Models;
using JC.Core.Extensions;

namespace Finance_Horizon.Models.ViewModels;

public class RecurringPaymentViewModel
{
    public string Id { get; }
    public string OwnerId { get; }
    public string? AccountId { get; }
    public string AccountName { get; }
    
    public string Name { get; }
    public string? Description { get; }
    public PaymentOccurrence Occurrence { get; }
    public string OccurrenceDisplay => Occurrence.ToDisplayName();
    
    public IReadOnlyList<RPRateViewModel> Rates { get; set; } = [];

    public RecurringPaymentViewModel(RecurringPayment rp)
    {
        Id = rp.Id;
        OwnerId = rp.OwnerId;
        AccountId = rp.AccountId;
        AccountName = rp.Account?.Name ?? "No Linked Account";
        
        Name = rp.Name;
        Description = rp.Description;
        Occurrence = rp.Occurrence;
    }

    public RecurringPaymentViewModel(RecurringPayment rp, IEnumerable<RecurringPaymentRate> rates) 
        : this(rp)
    {
        Rates = rates.Select(r => new RPRateViewModel(r)).ToList();
    }
}