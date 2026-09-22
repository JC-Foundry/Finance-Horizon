using FH.Data.Enums;
using Finance_Horizon.Enums.Signals;
using Finance_Horizon.Helpers.Reports;
using Finance_Horizon.Models.Reports;
using Finance_Horizon.Models.Verdicts;
using Finance_Horizon.Services.Reports;

namespace Finance_Horizon.Services.Verdicts.Signals;

/// <summary>
/// How much of the time current accounts sat below zero.
/// </summary>
/// <remarks>
/// The first signal that reads where a figure stands rather than which way it is heading. Everything else here is
/// direction, comparison or swing, so a current account steadily overdrawn reads as perfectly healthy.
/// <para>
/// <b>Persistence, not depth.</b> How far below zero a current account goes is not comparable, because the snapshot
/// convention decides whether a figure is taken before or after payday, and someone recording before payday may sit a
/// little below zero every month quite comfortably. How <i>often</i> is a different claim: a month below zero says
/// little, and every month below zero says the account never recovers even at the fullest point of its own cycle.
/// </para>
/// <para>
/// <b>Current accounts only.</b> Savings and what is owed on a card cannot be below zero, so for them this could only
/// ever conclude that they never were, which is a row in the detailed report carrying no information. Recurring payments
/// have no level to read at all.
/// </para>
/// <para>
/// Neutral, as every signal is: it says how often, never whether that is a problem. A question decides.
/// </para>
/// </remarks>
public class OverdrawnSignal : PositionSignal
{
    /// <summary>The fewest recorded months the count is worked out from.</summary>
    private const int MinimumMonths = 3;

    public OverdrawnSignal(PositionsCache positions)
        : base(positions)
    {
    }

    public override SignalDefinition Definition { get; } = new(
        SignalIdDictionary.Overdrawn,
        "Below zero",
        "How many of the months current accounts were below zero, taken together.",
        SignalKind.Level,
        // A plain count of recorded figures, giving up nothing, but of one moment each rather than of how they moved
        SignalWeight.Medium,
        SignalHorizons.All)
    {
        ReportId = ReportIdDictionary.AccountValue
    };

    protected override SignalFinding MeasureFor(PositionSignalContext context)
    {
        var openWindow = context.OpenWindow;
        var horizon = context.HorizonMonths;
        var first = openWindow.AddMonths(1 - horizon);

        var evidence = EvidenceFor(context, (first, openWindow));

        // Savings and credit have no below zero to read, so nothing is concluded about them at all
        if (context.Type != AccountType.Debit)
            return NotEnough(context, evidence, 0,
                "Only current accounts can be below zero, so there is nothing to read here.");

        var figures = ValuesBetween(context.Total, first, openWindow);
        var length = Share(figures.Count, horizon);

        if (figures.Count < MinimumMonths)
            return NotEnough(context, evidence, length,
                "Too few months are recorded to say how often they were below zero.");

        var below = figures.Count(f => f < 0);

        var conclusion = below == figures.Count ? SignalConclusion.AlwaysBelowZero
            : below > 0 ? SignalConclusion.SometimesBelowZero
            : SignalConclusion.NeverBelowZero;

        // Nothing sits near a line here: a figure is below zero or it is not, and the months are counted exactly
        return Finding(context, conclusion, evidence,
                new SignalConfidence(evidence.Coverage, length, Freshness(evidence, context), 1))
            with
            {
                Details = [CountLine(below, figures.Count), $"At their lowest they came to {figures.Min():C}"]
            };
    }

    private static string CountLine(int below, int months) => below switch
    {
        0 => $"Never below zero in the {months} months recorded",
        _ when below == months => $"Below zero in every one of the {months} months recorded",
        1 => $"Below zero in 1 of the {months} months recorded",
        _ => $"Below zero in {below} of the {months} months recorded"
    };
}
