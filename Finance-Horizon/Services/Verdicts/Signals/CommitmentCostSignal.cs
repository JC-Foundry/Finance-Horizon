using Finance_Horizon.Abstractions;
using Finance_Horizon.Enums;
using Finance_Horizon.Enums.Signals;
using Finance_Horizon.Helpers.Reports;
using Finance_Horizon.Models.Reports;
using Finance_Horizon.Models.Verdicts;
using Finance_Horizon.Services.Reports;

namespace Finance_Horizon.Services.Verdicts.Signals;

/// <summary>
/// Whether what recurring payments cost is creeping up: their monthly cost today against a horizon ago, as report 6 plots it.
/// </summary>
/// <remarks>
/// Anchored on today rather than the open window, since prices are known to the day. Prices are exact, so any change is a
/// real one and nothing sits near a line. What cannot be told apart is a payment that is new from one only entered since,
/// which is what its confidence reflects.
/// </remarks>
public class CommitmentCostSignal : ISignal
{
    private readonly CommitmentsCache _commitments;

    public CommitmentCostSignal(CommitmentsCache commitments)
    {
        _commitments = commitments;
    }

    public SignalDefinition Definition { get; } = new(
        SignalIdDictionary.CommitmentCost,
        "Commitment cost",
        "What recurring payments cost a month now, against what they cost a few months ago.",
        SignalKind.Direction,
        // A comparison of exact prices, so it weighs most
        SignalWeight.High,
        SignalHorizons.All)
    {
        ReportId = ReportIdDictionary.RecurringPaymentCost
    };

    public async Task<IReadOnlyList<SignalFinding>> Measure()
    {
        var data = await _commitments.Get();
        var today = DateTime.Today;

        return Definition.Horizons
            .Select(horizon => MeasureFor(data, today, horizon))
            .ToList()
            .AsReadOnly();
    }

    private SignalFinding MeasureFor(CommitmentsData data, DateTime today, int horizon)
    {
        var earlier = today.AddMonths(-horizon);

        // Cancelled payments included: one cancelled since cost something then and nothing now, which is a real fall
        var costs = data.Payments
            .Select(payment =>
            {
                var timeline = CommitmentAnalysis.Timeline(payment, CommitmentUnit.Monthly);
                return (payment.Name, Now: timeline.ValueOn(today), Then: timeline.ValueOn(earlier));
            })
            .Where(c => c.Now is not null || c.Then is not null)
            .ToList();

        var evidence = new SignalEvidence(horizon, horizon, costs.Count, costs.Count,
            costs.Select(c => c.Name).ToList().AsReadOnly(), [], new DateTime(today.Year, today.Month, 1));

        if (costs.Count == 0)
            return new SignalFinding(Definition, SignalSubject.RecurringPayments, horizon, today,
                    SignalConclusion.NotEnoughToSay, evidence, new SignalConfidence(0, 0, 1, 0))
                with
                {
                    Details = [$"No recurring payment was running now or {horizon} months ago."]
                };

        var now = costs.Sum(c => c.Now ?? 0);
        var then = costs.Sum(c => c.Then ?? 0);

        // What is paid now with no price a horizon ago may be new, or may only have been entered since
        var withoutHistory = costs.Where(c => c.Now is not null && c.Then is null).ToList();
        var costWithoutHistory = withoutHistory.Sum(c => c.Now ?? 0);
        var length = now == 0 ? 1 : Math.Clamp((now - costWithoutHistory) / now, 0, 1);

        var change = now - then;
        var conclusion = change > 0 ? SignalConclusion.Rising
            : change < 0 ? SignalConclusion.Falling
            : SignalConclusion.Flat;

        var details = new List<string> { $"Costs {now:C} a month now, against {then:C} {horizon} months ago" };

        if (withoutHistory.Count > 0)
            details.Add(withoutHistory.Count == 1
                ? $"1 payment costing {costWithoutHistory:C} a month had no price {horizon} months ago, so may be new or only entered since"
                : $"{withoutHistory.Count} payments costing {costWithoutHistory:C} a month had no price {horizon} months ago, so may be new or only entered since");

        return new SignalFinding(Definition, SignalSubject.RecurringPayments, horizon, today, conclusion, evidence,
                new SignalConfidence(evidence.Coverage, length, 1, 1))
            with
            {
                Change = new SignalChange(change, SignalChangeUnit.PerMonth),
                Details = details.AsReadOnly()
            };
    }
}
