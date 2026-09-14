using Finance_Horizon.Models.Reports;
using JC.Core.Models;
using Microsoft.Extensions.Caching.Memory;

namespace Finance_Horizon.Services.Reports;

/// <summary>
/// Every recurring payment and what it has cost over time, for reports to read.
/// </summary>
public class CommitmentsCache : ReportBaseCache<CommitmentsData>
{
    private readonly RecurringPaymentService _payments;

    public CommitmentsCache(IMemoryCache cache,
        IUserInfo userInfo,
        RecurringPaymentService payments)
        : base(cache, userInfo)
    {
        _payments = payments;
    }

    protected override string DataName => "Commitments";

    protected override async Task<CommitmentsData> Load()
    {
        // Cancelled payments included: deleting a payment cancels it and leaves its prices in place
        var payments = await _payments.GetRecurringPaymentEntitiesIncludingDeleted();
        var rates = (await _payments.GetRateEntitiesIncludingHistory(payments.Select(p => p.Id).ToArray()))
            .ToLookup(r => r.RecurringPaymentId);

        var commitments = payments
            .Select(p => new CommitmentPayment(p.Id, p.Name, p.Occurrence, p.AccountId, p.Account?.Name,
                CancelledOn(p.IsDeleted, p.DeletedUtc),
                rates[p.Id]
                    .OrderBy(r => r.EffectiveFrom)
                    .Select(r => new CommitmentRate(r.EffectiveFrom.Date, r.EffectiveTo?.Date, r.Amount))
                    .ToList()
                    .AsReadOnly()))
            .ToList()
            .AsReadOnly();

        return new CommitmentsData(commitments);
    }

    // The day in local time, which is the day the person deleted it. A deletion missing its stamp is counted from today,
    // so a cancelled payment is never mistaken for a running one.
    private static DateTime? CancelledOn(bool isDeleted, DateTime? deletedUtc)
        => isDeleted ? (deletedUtc ?? DateTime.UtcNow).ToLocalTime().Date : null;
}
