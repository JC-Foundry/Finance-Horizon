using System.Globalization;
using Finance_Horizon.Abstractions;
using Finance_Horizon.Enums.Reports;
using Finance_Horizon.Helpers.Reports;
using Finance_Horizon.Models.Reports;

namespace Finance_Horizon.Services.Reports.Builders;

/// <summary>
/// Report 8a: which way each kind of money is really heading, underneath the month-to-month noise.
/// </summary>
/// <remarks>
/// The first report to interpret the data rather than plot it as recorded. The actual total is drawn faintly beneath the
/// average, even though report 1 draws the same total on the same page, so what was smoothed stays in view.
/// </remarks>
public class RollingAverageReport : IReportBuilder
{
    private const string WindowOption = "window";

    private readonly PositionsCache _positions;

    public RollingAverageReport(PositionsCache positions)
    {
        _positions = positions;
    }

    public ReportDefinition Definition { get; } = new(
        ReportIdDictionary.RollingAverage,
        "Rolling average",
        "Underneath the month-to-month noise, which way is each kind of money really heading?",
        "bi bi-activity",
        ReportSubject.Accounts,
        // Monthly ranges only: an average across yearly readings means little
        ReportRange.All.Where(r => r.Kind == ReportRangeKind.Months).ToList().AsReadOnly(),
        ReportRange.TwelveMonths)
    {
        Options =
        [
            new ReportOption(WindowOption, "Window",
                [new ReportChoice("3", "3 months"), new ReportChoice("6", "6 months"), new ReportChoice("12", "12 months")],
                "3")
        ]
    };

    public async Task<IReadOnlyList<ReportBlock>> Build(ReportFilter filter)
    {
        var data = await _positions.Get();
        var range = filter.RequiredRange;
        var periods = range.GetPeriods(data.OpenWindow);

        // Already checked against the option's choices, so it is always one of them
        var window = int.Parse(filter.Options[WindowOption], CultureInfo.InvariantCulture);

        return TypeCharts.For(data, filter)
            .Select(ReportBlock (source) => ChartFor(source, periods, range.Kind, window))
            .ToList()
            .AsReadOnly();
    }

    private static TimeSeriesChart ChartFor(TypeChartSource source, ReportPeriods periods, ReportRangeKind interval,
        int window)
    {
        var total = PositionAnalysis.Total(source.Accounts);
        var actual = SeriesAnalysis.AtReadings(total.Totals, periods.Readings);

        // Averaged over every month the totals hold, so a window at the start of the range reaches back before it
        var rolling = SeriesAnalysis.RollingMean(total.Totals, window, periods.Readings);

        var totalPoints = actual.Values
            .Select(reading => new ReportPoint(reading.Key, reading.Value,
                ReportTooltips.Lines(reading.Key, reading.Value, total.Coverage[reading.Key],
                    PositionAnalysis.NotesAt(source.Accounts, reading.Key), nameAccounts: true)))
            .ToList()
            .AsReadOnly();

        var averagePoints = rolling.Averages.Values
            .Select(reading => new ReportPoint(reading.Key, reading.Value,
                ReportTooltips.AverageLines(reading.Key, reading.Value, rolling.MonthsAveraged[reading.Key],
                    actual.TryGetValue(reading.Key, out var monthTotal) ? monthTotal : null)))
            .ToList()
            .AsReadOnly();

        // The total first, so the average is drawn over it
        ReportSeries[] series =
        [
            new("Total", TimeSeriesStyle.SplineArea, totalPoints)
            {
                Colour = source.Colour,
                Emphasis = SeriesEmphasis.Faint
            },
            new($"{window}-month average", TimeSeriesStyle.Spline, averagePoints) { Colour = source.Colour }
        ];

        return new TimeSeriesChart(source.Title, periods.Start, periods.End, interval, series)
        {
            Subtitle = source.Subtitle,
            ValueAxisFromZero = true,
            Pickers = [source.Picker]
        };
    }
}
