using FH.Data.Models;

namespace Finance_Horizon.Models.ViewModels;

public class RPRateViewModel
{
    public string Id { get; }
    public string RecurringPaymentId { get; }
    
    public decimal Amount { get; }
    
    public DateTime EffectiveFrom { get; }
    public string EffectiveFromDisplay => EffectiveFrom.ToString("d");
    
    public DateTime? EffectiveTo { get; }
    public string EffectiveToDisplay => EffectiveTo?.ToString("d") ?? "Forever";
    
    public bool IsCurrent => EffectiveFrom.Date <= DateTime.UtcNow.Date && (EffectiveTo == null || EffectiveTo.Value.Date >= DateTime.UtcNow.Date);
    
    public bool IsHistorical => EffectiveTo.HasValue && EffectiveTo.Value.Date < DateTime.UtcNow.Date;

    public bool IsFuture => EffectiveFrom.Date > DateTime.UtcNow.Date;

    public RPRateViewModel(RecurringPaymentRate rpRate)
    {
        Id = rpRate.Id;
        RecurringPaymentId = rpRate.RecurringPaymentId;
        Amount = rpRate.Amount;
        EffectiveFrom = rpRate.EffectiveFrom;
        EffectiveTo = rpRate.EffectiveTo;
    }
}