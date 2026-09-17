using Finance_Horizon.Abstractions;
using Finance_Horizon.Enums.Reports;
using Finance_Horizon.Helpers.Reports;
using Finance_Horizon.Models.Reports;

namespace Finance_Horizon.Services.Reports.Builders;

/// <summary>
/// Report 1: where each kind of money stands. One chart per account type, drawing the total of its chosen accounts.
/// </summary>
/// <remarks>
/// One of the rawest reports: the data as recorded, added up within a type, with no analysis or projection.
/// </remarks>
public class AccountValueReport : IReportBuilder
{
    private readonly PositionsCache _positions;

    public AccountValueReport(PositionsCache positions)
    {
        _positions = positions;
    }

    public ReportDefinition Definition { get; } = new(
        ReportIdDictionary.AccountValue,
        "Account value over time",
        "Where does each kind of money stand, and which way is it heading?",
        "bi bi-graph-up",
        ReportSubject.Accounts,
        ReportRange.All,
        ReportRange.TwelveMonths);

    public async Task<IReadOnlyList<ReportBlock>> Build(ReportFilter filter)
    {
        var data = await _positions.Get();
        var range = filter.RequiredRange;
        var periods = range.GetPeriods(data.OpenWindow);

        return TypeCharts.For(data, filter)
            .Select(ReportBlock (source) => ChartFor(source, periods, range.Kind))
            .ToList()
            .AsReadOnly();
    }

    private static TimeSeriesChart ChartFor(TypeChartSource source, ReportPeriods periods, ReportRangeKind interval)
    {
        var total = PositionAnalysis.Total(source.Accounts);
        var readings = SeriesAnalysis.AtReadings(total.Totals, periods.Readings);

        var points = readings.Values
            .Select(reading => new ReportPoint(reading.Key, reading.Value,
                ReportTooltips.Lines(reading.Key, reading.Value, total.Coverage[reading.Key],
                    PositionAnalysis.NotesAt(source.Accounts, reading.Key), nameAccounts: true)))
            .ToList()
            .AsReadOnly();

        var series = new ReportSeries(source.Title, TimeSeriesStyle.SplineArea, points) { Colour = source.Colour };

        return new TimeSeriesChart(source.Title, periods.Start, periods.End, interval, [series])
        {
            Subtitle = source.Subtitle,
            ValueAxisFromZero = true,
            Pickers = [source.Picker],
            Annotations = StartsWithin(total, readings, periods)
        };
    }

    // Where an account starts counting the total steps up, and the chart says so, or the step reads as money gained.
    // Labelled at the first reading that includes it. An account already counting when the range begins has no step
    // on this chart, and several starting together share one label.
    private static IReadOnlyList<ReportAnnotation> StartsWithin(TypeTotal total, MonthlySeries readings,
        ReportPeriods periods)
    {
        var annotations = new List<ReportAnnotation>();

        foreach (var group in total.Starts.GroupBy(s => periods.Readings.FirstOrDefault(r => r >= s.Month)))
        {
            if (group.Key <= periods.Start || !readings.TryGetValue(group.Key, out var value))
                continue;

            annotations.Add(new ReportAnnotation(group.Key, value,
                $"{string.Join(", ", group.Select(s => s.AccountName))} added"));
        }

        return annotations.AsReadOnly();
    }
}
