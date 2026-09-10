using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using FH.Data.Models;

namespace Finance_Horizon.Models.InputModels;

public class RecurringPaymentRateInputModel
{
    [Required]
    [DisplayName("Amount")]
    public decimal? Amount { get; set; }

    [DisplayName("Start today")]
    public bool StartToday { get; set; } = true;

    [DataType(DataType.Date)]
    [DisplayName("Effective from")]
    public DateTime? EffectiveFrom { get; set; }
    
    [DataType(DataType.Date)]
    [DisplayName("Effective to")]
    public DateTime? EffectiveTo { get; set; }

    /// <summary>
    /// Applies the input to a new rate.
    /// </summary>
    /// <remarks>
    /// The start date is left alone when the rate starts today, because the service's own
    /// start-now method stamps it. Both dates on the entity have private setters and can only be
    /// moved through <see cref="RecurringPaymentRate.StartRate"/>, which pins the value to midnight.
    /// </remarks>
    public void FillForNew(RecurringPaymentRate rate)
    {
        //Always null to for new:
        EffectiveTo = null;
        rate.Amount = Amount ?? 0;

        if (!StartToday && EffectiveFrom.HasValue)
            rate.StartRate(EffectiveFrom.Value);
    }

    public void FillForHistorical(RecurringPaymentRate rate)
    {
        //Always false for historical:
        StartToday = false;
        rate.Amount = Amount ?? 0;
        
        rate.StartRate(EffectiveFrom);
        rate.EndRate(EffectiveTo);
    }
}
