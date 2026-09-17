using Finance_Horizon.Enums.Signals;
using Finance_Horizon.Helpers.Reports;
using Finance_Horizon.Models.Reports;
using Finance_Horizon.Models.Verdicts;
using Finance_Horizon.Services.Reports;

namespace Finance_Horizon.Services.Verdicts.Signals;

/// <summary>
/// How consistently each type moves one way: how many of the horizon's months its total rose and how many it fell.
/// </summary>
/// <remarks>
/// Rising or falling only where at least two months in three moved that way; otherwise flat. It says nothing about how
/// far each month moved, which the other direction signals measure.
/// </remarks>
public class MonthlyMovementSignal : PositionSignal
{
    // The share of months that have to move one way for the months to read as heading that way
    private const decimal ConsistentShare = 2m / 3m;

    public MonthlyMovementSignal(PositionsCache positions)
        : base(positions)
    {
    }

    public override SignalDefinition Definition { get; } = new(
        SignalIdDictionary.MonthlyMovement,
        "Monthly movement",
        "How many of the last few months rose, and how many fell.",
        SignalKind.Direction,
        // A count of months throws away how far each one moved, so it weighs least
        SignalWeight.Low,
        SignalHorizons.SixAndTwelve)
    {
        ReportId = ReportIdDictionary.Movement
    };

    protected override SignalFinding MeasureFor(PositionSignalContext context)
    {
        var openWindow = context.OpenWindow;
        var horizon = context.HorizonMonths;

        var spans = SeriesAnalysis.MonthlySpans(openWindow.AddMonths(1 - horizon), openWindow);
        var movements = SeriesAnalysis.Movements(context.Total, spans);

        var evidence = EvidenceFor(context, (openWindow.AddMonths(-horizon), openWindow));
        var length = Share(movements.Count, horizon);

        if (movements.Count == 0)
            return NotEnough(context, evidence, length, "No month in this stretch was recorded at both ends.");

        var rose = movements.Count(m => m.Change > 0);
        var fell = movements.Count(m => m.Change < 0);
        var roseShare = (decimal)rose / movements.Count;
        var fellShare = (decimal)fell / movements.Count;

        var conclusion = roseShare >= ConsistentShare ? SignalConclusion.Rising
            : fellShare >= ConsistentShare ? SignalConclusion.Falling
            : SignalConclusion.Flat;

        // Measured from the line at two months in three, and full a third of the way past it either side
        var clarity = Math.Min(1, Math.Abs(Math.Max(roseShare, fellShare) - ConsistentShare) / (1 - ConsistentShare));
        var average = movements.Average(m => m.Change);

        return Finding(context, conclusion, evidence,
                new SignalConfidence(evidence.Coverage, length, Freshness(evidence, context), clarity))
            with
            {
                Change = new SignalChange(average, SignalChangeUnit.PerMonth),
                Details = [$"Rose in {rose} and fell in {fell} of {movements.Count} months", MovementLine(average, movements.Count)]
            };
    }
}
