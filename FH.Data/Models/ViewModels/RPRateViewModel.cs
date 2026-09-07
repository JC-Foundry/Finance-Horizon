namespace FH.Data.Models.ViewModels;

public class RPRateViewModel
{
    public string Id { get; }
    public string RecurringPaymentId { get; }
    
    public decimal Amount { get; }
    
    public DateTime EffectiveFrom { get; }
    public string EffectiveFromDisplay => EffectiveFrom.ToLocalTime().ToString("d");
    
    public DateTime? EffectiveTo { get; }
    public string? EffectiveToDisplay => EffectiveTo?.ToLocalTime().ToString("d");

    public RPRateViewModel(RecurringPaymentRate rpRate)
    {
        Id = rpRate.Id;
        RecurringPaymentId = rpRate.RecurringPaymentId;
        Amount = rpRate.Amount;
        EffectiveFrom = rpRate.EffectiveFrom;
        EffectiveTo = rpRate.EffectiveTo;
    }
}