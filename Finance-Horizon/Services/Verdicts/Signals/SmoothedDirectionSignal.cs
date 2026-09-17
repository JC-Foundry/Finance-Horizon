using Finance_Horizon.Enums.Signals;
using Finance_Horizon.Helpers.Reports;
using Finance_Horizon.Models.Reports;
using Finance_Horizon.Models.Verdicts;
using Finance_Horizon.Services.Reports;

namespace Finance_Horizon.Services.Verdicts.Signals;

/// <summary>
/// Which way each type is really heading underneath the month-to-month noise: direction judged on its total's rolling
/// average.
/// </summary>
/// <remarks>
/// Exactly how the Dashboard's trend tiles judge direction, smoothed over the same months.
/// </remarks>
public class SmoothedDirectionSignal : PositionSignal
{
    public SmoothedDirectionSignal(PositionsCache positions)
        : base(positions)
    {
    }

    public override SignalDefinition Definition { get; } = new(
        SignalIdDictionary.SmoothedDirection,
        "Smoothed direction",
        "Which way the rolling average is heading, against how far its usual monthly swing alone could have carried it.",
        SignalKind.Direction,
        // Smoothing blurs where a change happened and lags behind it, so it weighs least
        SignalWeight.Low,
        SignalHorizons.SixAndTwelve)
    {
        ReportId = ReportIdDictionary.RollingAverage
    };

    protected override SignalFinding MeasureFor(PositionSignalContext context)
    {
        // Every month the year of movements is measured between, the first average reaching back before it
        var months = Enumerable.Range(0, SeriesAnalysis.WobbleBaselineMonths + 1)
            .Select(i => context.OpenWindow.AddMonths(i - SeriesAnalysis.WobbleBaselineMonths))
            .ToList();

        // Says which series it swung by, since the total's own swing sits beside this one under the same subject
        return MeasureDirection(context,
            SeriesAnalysis.RollingMean(context.Total, SeriesAnalysis.SmoothingMonths, months).Averages,
            $"Smoothed over {SeriesAnalysis.SmoothingMonths} months, usually swings");
    }
}
