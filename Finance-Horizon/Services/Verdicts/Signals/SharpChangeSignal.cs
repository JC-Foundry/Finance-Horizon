using Finance_Horizon.Enums.Signals;
using Finance_Horizon.Helpers.Reports;
using Finance_Horizon.Models.Reports;
using Finance_Horizon.Models.Verdicts;
using Finance_Horizon.Services.Reports;

namespace Finance_Horizon.Services.Verdicts.Signals;

/// <summary>
/// Whether each type stepped to a new level at some point in the last five years, and when.
/// </summary>
/// <remarks>
/// A step is not an unusual month. An unusual month is a spike that reverts, which report 8c finds and the unusual
/// months signal reports; a step is a move to a level the figure then keeps, such as a change in how a card is used.
/// Nothing else tells those apart, and the months that stood out are only read two years back in any case.
/// <para>
/// Found by walking every month with <see cref="DriftAnalysis.StepWindowMonths"/> months either side, so a step is dated
/// to the month it happened rather than to a boundary chosen in advance.
/// </para>
/// </remarks>
public class SharpChangeSignal : PositionSignal
{
    public SharpChangeSignal(PositionsCache positions)
        : base(positions)
    {
    }

    public override SignalDefinition Definition { get; } = new(
        SignalIdDictionary.SharpChange,
        "Sharp change",
        "A move to a new level that the figure then kept, rather than a month that stood out and came back.",
        SignalKind.SharpChange,
        // A step is a plain reading of two stretches of months, so it weighs as much as anything that gives up no detail
        SignalWeight.Medium,
        SignalHorizons.FiveYears)
    {
        ReportId = ReportIdDictionary.Movement
    };

    protected override SignalFinding MeasureFor(PositionSignalContext context)
    {
        var openWindow = context.OpenWindow;
        var from = openWindow.AddMonths(1 - context.HorizonMonths);

        var evidence = EvidenceFor(context, (from, openWindow));
        var series = SeriesAnalysis.AtReadings(context.Total, MonthsFrom(from, openWindow));

        // The same swing every verdict measures against, so a step is judged on the figure's own terms
        var movements = UsualMovements(context);
        var length = Share(series.Values.Count(), context.HorizonMonths);

        if (SeriesAnalysis.WobbleWithout(movements, context.StoodOut) is not { } swing)
            return NotEnough(context, evidence, length,
                "Too few months have moved to tell a step from the usual swing.");

        if (series.Values.Count() < DriftAnalysis.StepWindowMonths * 2 + DriftAnalysis.StepSettleMonths)
            return NotEnough(context, evidence, length,
                $"A step needs {DriftAnalysis.StepWindowMonths} settled months either side of it to be seen.");

        var steps = DriftAnalysis.FindSteps(series, swing);

        if (steps.Count == 0)
            return Finding(context, SignalConclusion.NoStep, evidence,
                    new SignalConfidence(evidence.Coverage, length, Freshness(evidence, context), 1))
                with
                {
                    Details = ["Moved to no new level it then kept"],
                    Context = UsualSwingLine(swing)
                };

        // The largest decides which way it is read, since that is the change the figure actually carried
        var largest = steps.MaxBy(s => Math.Abs(s.Change))!;
        var line = swing * DriftAnalysis.StepDeviations;

        return Finding(context,
                largest.Change > 0 ? SignalConclusion.SteppedUp : SignalConclusion.SteppedDown, evidence,
                new SignalConfidence(evidence.Coverage, length, Freshness(evidence, context),
                    ClarityAgainstLine(largest.Change, line)))
            with
            {
                Change = new SignalChange(largest.Change, SignalChangeUnit.BetweenAverages),
                FlaggedMonths = steps
                    .OrderByDescending(s => s.Month)
                    .Select(s => new FlaggedMonth(s.Month, s.Change))
                    .ToList()
                    .AsReadOnly(),
                Details = steps
                    .OrderByDescending(s => s.Month)
                    .Select(StepLine)
                    .ToList()
                    .AsReadOnly(),
                Context = UsualSwingLine(swing)
            };
    }

    private static string StepLine(LevelStep step)
        => $"From {step.Month.ToString(ReportTooltips.MonthFormat)} it moved from about {step.Before:C} " +
           $"to about {step.After:C} over a few months, and stayed there";
}
