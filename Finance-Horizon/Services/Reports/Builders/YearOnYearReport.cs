using System.Globalization;
using Finance_Horizon.Abstractions;
using Finance_Horizon.Enums.Reports;
using Finance_Horizon.Helpers.Reports;
using Finance_Horizon.Models.Reports;

namespace Finance_Horizon.Services.Reports.Builders;

/// <summary>
/// Report 4: whether each kind of money is ahead of or behind where it was at the same point in earlier years.
/// </summary>
/// <remarks>
/// Comparing the same month takes out the season, such as a December spike on a card, and much of the recording
/// convention's effect. Always the rolling twelve months ending at the open window, so the report offers no range.
/// </remarks>
public class YearOnYearReport : IReportBuilder
{
    private const string EarlierYearsOption = "years";

    private readonly PositionsCache _positions;

    public YearOnYearReport(PositionsCache positions)
    {
        _positions = positions;
    }

    public ReportDefinition Definition { get; } = new(
        ReportIdDictionary.YearOnYear,
        "Year-on-year comparison",
        "Am I ahead of or behind where I was this time last year?",
        "bi bi-calendar3-range",
        ReportSubject.Accounts,
        [],
        null)
    {
        Options =
        [
            new ReportOption(EarlierYearsOption, "Earlier years",
                [new ReportChoice("1", "1 year"), new ReportChoice("2", "2 years"), new ReportChoice("3", "3 years")],
                "1")
        ]
    };

    public async Task<IReadOnlyList<ReportBlock>> Build(ReportFilter filter)
    {
        var data = await _positions.Get();

        // The rolling year: the twelve months ending at the open window, which are the twelve spans' ends
        var months = ReportRange.TwelveMonths.GetPeriods(data.OpenWindow).Spans
            .Select(s => s.To)
            .ToList()
            .AsReadOnly();

        // Already checked against the option's choices, so it is always one of them
        var earlierYears = int.Parse(filter.Options[EarlierYearsOption], CultureInfo.InvariantCulture);

        return TypeCharts.For(data, filter)
            .Select(ReportBlock (source) => ChartFor(source, months, earlierYears))
            .ToList()
            .AsReadOnly();
    }

    private static TimeSeriesChart ChartFor(TypeChartSource source, IReadOnlyList<DateTime> months, int earlierYears)
    {
        var total = PositionAnalysis.Total(source.Accounts);
        var thisYear = SeriesAnalysis.AtReadings(total.Totals, months);

        var series = new List<ReportSeries>
        {
            new("This year", TimeSeriesStyle.Spline, thisYear.Values
                .Select(reading => new ReportPoint(reading.Key, reading.Value,
                    ReportTooltips.Lines(reading.Key, reading.Value, total.Coverage[reading.Key],
                        PositionAnalysis.NotesAt(source.Accounts, reading.Key), nameAccounts: true)))
                .ToList()
                .AsReadOnly())
            {
                Colour = source.Colour
            }
        };

        for (var yearsBack = 1; yearsBack <= earlierYears; yearsBack++)
        {
            var earlier = SeriesAnalysis.AtReadings(total.Totals, months.Select(m => m.AddYears(-yearsBack)));

            // A year with nothing recorded draws no line, rather than an empty entry in the legend
            if (earlier.IsEmpty)
                continue;

            // Moved forward onto this year's months, so September sits over September, while the tooltip still says
            // which year the figure belongs to
            var points = SeriesAnalysis.ShiftYears(earlier, yearsBack).Values
                .Select(point => new ReportPoint(point.Key, point.Value,
                    ReportTooltips.EarlierYearLines(point.Key.AddYears(-yearsBack), point.Value,
                        thisYear.TryGetValue(point.Key, out var current) ? current : null)))
                .ToList()
                .AsReadOnly();

            series.Add(new ReportSeries(NameOf(yearsBack), TimeSeriesStyle.Spline, points)
            {
                Colour = source.Colour,
                Distance = yearsBack
            });
        }

        return new TimeSeriesChart(source.Title, months[0], months[^1], ReportRangeKind.Months, series.AsReadOnly())
        {
            Subtitle = source.Subtitle,
            Pickers = [source.Picker]
        };
    }

    private static string NameOf(int yearsBack) => yearsBack == 1 ? "Last year" : $"{yearsBack} years earlier";
}
