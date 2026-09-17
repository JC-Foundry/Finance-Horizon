using Finance_Horizon.Enums.Signals;
using Finance_Horizon.Helpers.Reports;
using Finance_Horizon.Models.Reports;
using Finance_Horizon.Models.Verdicts;
using Finance_Horizon.Services.Reports;

namespace Finance_Horizon.Services.Verdicts.Signals;

/// <summary>
/// Whether each type swings more or less than it did: how much its total's monthly movements spread now against the same
/// months a year earlier.
/// </summary>
/// <remarks>
/// Compared as a ratio, so a type that swings by £300 a month is measured against its own £200 rather than against a
/// fixed amount. The same months a year apart, so the season is the same on both sides. Months that stood out are left
/// aside on both sides, so one exceptional month does not read as swinging more: unusual months are a signal of their own.
/// </remarks>
public class SteadinessSignal : PositionSignal
{
    // How many times more, or less, a figure has to swing to count as swinging more, or as steadier
    private const double SwingRatio = 1.5;

    // The fewest months of movement a swing is measured from on either side
    private const int MinimumMovements = 3;

    public SteadinessSignal(PositionsCache positions)
        : base(positions)
    {
    }

    public override SignalDefinition Definition { get; } = new(
        SignalIdDictionary.Steadiness,
        "Steadiness",
        "How much the monthly movements swing now, against the same months a year earlier.",
        SignalKind.Steadiness,
        // Counts only where a question judges how much something swings. Elsewhere it is read alongside, adding colour.
        SignalWeight.Medium,
        SignalHorizons.SixAndTwelve)
    {
        ReportId = ReportIdDictionary.Movement
    };

    protected override SignalFinding MeasureFor(PositionSignalContext context)
    {
        var openWindow = context.OpenWindow;
        var horizon = context.HorizonMonths;

        var nowSpans = SeriesAnalysis.MonthlySpans(openWindow.AddMonths(1 - horizon), openWindow);
        var earlierSpans = SeriesAnalysis.MonthlySpans(openWindow.AddMonths(1 - horizon).AddYears(-1),
            openWindow.AddYears(-1));

        var now = SeriesAnalysis.Movements(context.Total, nowSpans);
        var earlier = SeriesAnalysis.Movements(context.Total, earlierSpans);

        var evidence = EvidenceFor(context,
            (openWindow.AddMonths(-horizon).AddYears(-1), openWindow.AddYears(-1)),
            (openWindow.AddMonths(-horizon), openWindow));
        var length = Share(Math.Min(now.Count, earlier.Count), horizon);

        if (now.Count < MinimumMovements || earlier.Count < MinimumMovements)
            return NotEnough(context, evidence, length,
                "Too few months moved, now or a year earlier, to compare how much it swings.");

        // Both measured, since each side has at least the two figures a spread needs. The months left aside are the ones
        // the unusual months signal names, on both sides, so nothing swings more merely by standing out.
        var nowSwing = SeriesAnalysis.SpreadWithout(now, context.StoodOut)!.Value;
        var earlierSwing = SeriesAnalysis.SpreadWithout(earlier, context.StoodOut)!.Value;

        SignalConclusion conclusion;
        decimal clarity;

        if (nowSwing == 0 || earlierSwing == 0)
        {
            // No ratio to measure, and nothing near a line: either nothing changed, or a side that never moved now does
            conclusion = nowSwing == earlierSwing ? SignalConclusion.AsSteady
                : nowSwing > earlierSwing ? SignalConclusion.SwingingMore
                : SignalConclusion.Steadier;
            clarity = 1;
        }
        else
        {
            // Measured on the log of the ratio, so twice as much and half as much sit equally far from as steady
            var distance = Math.Abs(Math.Log((double)(nowSwing / earlierSwing)));
            var line = Math.Log(SwingRatio);

            conclusion = distance <= line ? SignalConclusion.AsSteady
                : nowSwing > earlierSwing ? SignalConclusion.SwingingMore
                : SignalConclusion.Steadier;
            clarity = (decimal)Math.Min(1, Math.Abs(distance - line) / line);
        }

        return Finding(context, conclusion, evidence,
                new SignalConfidence(evidence.Coverage, length, Freshness(evidence, context), clarity))
            with
            {
                Change = new SignalChange(nowSwing - earlierSwing, SignalChangeUnit.PerMonth),
                Details =
                [
                    $"Swings by about {nowSwing:C} a month now, against {earlierSwing:C} a year earlier, leaving aside months that stood out"
                ]
            };
    }
}
