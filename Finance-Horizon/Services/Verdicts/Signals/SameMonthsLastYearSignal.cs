using Finance_Horizon.Enums;
using Finance_Horizon.Models.Reports;
using Finance_Horizon.Models.Verdicts;
using Finance_Horizon.Services.Reports;

namespace Finance_Horizon.Services.Verdicts.Signals;

/// <summary>
/// Whether each type stands higher or lower than a year ago: the last few months' average against the same months a year
/// earlier.
/// </summary>
/// <remarks>
/// Comparing the same months takes out the season, such as a December spike on a card, as report 4 does.
/// </remarks>
public class SameMonthsLastYearSignal : PositionSignal
{
    public SameMonthsLastYearSignal(PositionsCache positions)
        : base(positions)
    {
    }

    public override SignalDefinition Definition { get; } = new(
        SignalIdDictionary.SameMonthsLastYear,
        "Against the same months last year",
        "The average over the last few months against the average over the same months a year earlier.",
        SignalKind.Comparison,
        // A comparison loses nothing about the months it compares, so it weighs most
        SignalWeight.High,
        SignalHorizons.All)
    {
        ReportId = ReportIdDictionary.YearOnYear
    };

    protected override SignalFinding MeasureFor(PositionSignalContext context)
        => MeasureComparison(context,
            context.OpenWindow.AddMonths(1 - context.HorizonMonths).AddYears(-1),
            context.OpenWindow.AddYears(-1),
            "the same months a year earlier");
}
