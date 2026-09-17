using Finance_Horizon.Abstractions;
using Finance_Horizon.Enums.Reports;
using Finance_Horizon.Helpers.Reports;
using Finance_Horizon.Models.Reports;

namespace Finance_Horizon.Services.Reports.Builders;

/// <summary>
/// Report 3: how far each kind of money moved, month to month or year to year.
/// </summary>
/// <remarks>
/// A movement is the difference between two totals as recorded: a missing snapshot shows as a fall, and as a rise once
/// it is recorded. Movement is the closest thing to income the data holds, but it mixes saving, spending and interest,
/// so nothing here calls it a savings rate.
/// </remarks>
public class MovementReport : IReportBuilder
{
    private readonly PositionsCache _positions;

    public MovementReport(PositionsCache positions)
    {
        _positions = positions;
    }

    public ReportDefinition Definition { get; } = new(
        ReportIdDictionary.Movement,
        "Month-to-month movement",
        "Am I building or drawing down, and by how much?",
        "bi bi-bar-chart",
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

        // Coloured by whether each movement is good news, not by account type
        var points = SeriesAnalysis.Movements(total.Totals, periods.Spans)
            .Select(movement => new ReportPoint(movement.Span.To, movement.Change,
                ReportTooltips.MovementLines(movement, total.Coverage[movement.Span.From],
                    total.Coverage[movement.Span.To], PositionAnalysis.NotesAt(source.Accounts, movement.Span.To)))
            {
                Colour = source.ColourOfChange(movement.Change)
            })
            .ToList()
            .AsReadOnly();

        // The axis starts at the first span's end: the reading before it is only what the first column is measured
        // from, and holds no column of its own
        return new TimeSeriesChart(source.Title, periods.Spans[0].To, periods.End, interval,
            [new ReportSeries(source.Title, TimeSeriesStyle.Column, points)])
        {
            Subtitle = source.Subtitle,
            Pickers = [source.Picker]
        };
    }
}
