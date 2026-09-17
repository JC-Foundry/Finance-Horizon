using FH.Data.Enums;
using Finance_Horizon.Enums.Signals;
using Finance_Horizon.Helpers.Reports;
using Finance_Horizon.Models.Reports;
using Finance_Horizon.Models.Verdicts;
using Finance_Horizon.Services.Reports;

namespace Finance_Horizon.Services.Verdicts.Signals;

/// <summary>
/// Which way each type is projected to head: where report 8e's projection ends against where it starts.
/// </summary>
/// <remarks>
/// Flat wherever the band at the end still reaches back to the starting figure, since the projection cannot then say
/// which side of it things will land. The one account signal not read from the type's total: it reuses the projection
/// exactly as report 8e draws it, which works its movements out per account so the shape of earlier years is not repeated
/// with an account's start in it.
/// </remarks>
public class ProjectedDirectionSignal : PositionSignal
{
    public ProjectedDirectionSignal(PositionsCache positions)
        : base(positions)
    {
    }

    public override SignalDefinition Definition { get; } = new(
        SignalIdDictionary.ProjectedDirection,
        "Projected direction",
        "Where the projection ends against where it starts, and whether its band still reaches back to the start.",
        SignalKind.Direction,
        // An extrapolation of the same recent months other signals read directly, so it weighs least
        SignalWeight.Low,
        SignalHorizons.All)
    {
        ReportId = ReportIdDictionary.Projection
    };

    protected override SignalFinding MeasureFor(PositionSignalContext context)
    {
        var openWindow = context.OpenWindow;
        var horizon = context.HorizonMonths;
        var lookbackStart = openWindow.AddMonths(-horizon * ProjectionAnalysis.LookbackMonthsPerMonthAhead);

        var evidence = EvidenceFor(context, (lookbackStart, openWindow));
        var length = Share(evidence.MonthsRecorded, evidence.MonthsInWindow);

        var start = ProjectionAnalysis.StartAt(context.Accounts, openWindow);
        var projection = start is null
            ? null
            : ProjectionAnalysis.Project(context.Accounts, start, horizon, context.Type.CanFallBelowZero());

        if (start is null || projection is null)
            return NotEnough(context, evidence, length, "Not enough has been recorded to project this forward.");

        var end = projection[^1];

        // Above the line rather than from the low, since a floor at zero can narrow the band from below but never above
        var halfWidth = end.High - end.Value;
        var change = end.Value - start.Value;

        var conclusion = Math.Abs(change) <= halfWidth ? SignalConclusion.Flat
            : change > 0 ? SignalConclusion.Rising
            : SignalConclusion.Falling;

        return Finding(context, conclusion, evidence,
                new SignalConfidence(evidence.Coverage, length, Freshness(evidence, context),
                    ClarityAgainstLine(change, halfWidth)))
            with
            {
                Change = new SignalChange(change, SignalChangeUnit.OverHorizon),
                Details =
                [
                    $"Heading for {end.Value:C} by {end.Month.ToString(ReportTooltips.MonthFormat)}, from {start.Value:C}",
                    $"Could end anywhere between {end.Low:C} and {end.High:C}"
                ]
            };
    }
}
