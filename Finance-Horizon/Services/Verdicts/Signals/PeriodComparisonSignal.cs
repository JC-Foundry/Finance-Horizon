using Finance_Horizon.Enums.Signals;
using Finance_Horizon.Models.Reports;
using Finance_Horizon.Models.Verdicts;
using Finance_Horizon.Services.Reports;

namespace Finance_Horizon.Services.Verdicts.Signals;

/// <summary>
/// Whether each type stands higher or lower than it did: the last few months' average against the same number of months
/// before them.
/// </summary>
public class PeriodComparisonSignal : PositionSignal
{
    public PeriodComparisonSignal(PositionsCache positions)
        : base(positions)
    {
    }

    public override SignalDefinition Definition { get; } = new(
        SignalIdDictionary.PeriodComparison,
        "This stretch against the last",
        "The average over the last few months against the average over the same number of months before them.",
        SignalKind.Comparison,
        // A comparison loses nothing about the months it compares, so it weighs most
        SignalWeight.High,
        // Not twelve: the twelve months before the last twelve are the same months a year earlier, which
        // SameMonthsLastYear already compares, and counting it twice would give one measurement two votes. Two and three
        // years are here because nothing else can reach them without comparing months with themselves.
        SignalHorizons.ShortAndLongRun)
    {
        ReportId = ReportIdDictionary.AccountValue
    };

    protected override SignalFinding MeasureFor(PositionSignalContext context)
    {
        var earlierLast = context.OpenWindow.AddMonths(-context.HorizonMonths);

        return MeasureComparison(context, earlierLast.AddMonths(1 - context.HorizonMonths), earlierLast);
    }
}
