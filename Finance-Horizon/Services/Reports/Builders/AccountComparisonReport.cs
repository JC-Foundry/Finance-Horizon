using Finance_Horizon.Abstractions;
using Finance_Horizon.Enums.Reports;
using Finance_Horizon.Helpers.Reports;
using Finance_Horizon.Models.Reports;

namespace Finance_Horizon.Services.Reports.Builders;

/// <summary>
/// Report 5: each account on its own, compared with the others of its type.
/// </summary>
/// <remarks>
/// Figures as recorded, with no change since the start of the range worked out: every report so far plots the data as
/// it stands.
/// </remarks>
public class AccountComparisonReport : IReportBuilder
{
    private readonly PositionsCache _positions;

    public AccountComparisonReport(PositionsCache positions)
    {
        _positions = positions;
    }

    public ReportDefinition Definition { get; } = new(
        ReportIdDictionary.AccountComparison,
        "Account comparison",
        "Which of my accounts is doing the work, and which is standing still?",
        "bi bi-bar-chart-steps",
        ReportSubject.Accounts,
        ReportRange.All,
        ReportRange.TwelveMonths);

    public async Task<IReadOnlyList<ReportBlock>> Build(ReportFilter filter)
    {
        var data = await _positions.Get();
        var range = filter.RequiredRange;
        var periods = range.GetPeriods(data.OpenWindow);

        // A type with only one account has nothing to compare it with
        return TypeCharts.For(data, filter)
            .Where(source => source.OpenAccountCount > 1)
            .Select(ReportBlock (source) => ChartFor(source, periods, range.Kind))
            .ToList()
            .AsReadOnly();
    }

    private static TimeSeriesChart ChartFor(TypeChartSource source, ReportPeriods periods, ReportRangeKind interval)
    {
        // No colour of its own: accounts of one type are told apart by the chart's palette, since the type's shades
        // run out after three
        var series = source.Accounts
            .Select(account => new ReportSeries(account.Name, TimeSeriesStyle.Spline,
                SeriesAnalysis.AtReadings(account.Snapshots, periods.Readings).Values
                    .Select(reading => new ReportPoint(reading.Key, reading.Value,
                        ReportTooltips.Lines(reading.Key, reading.Value, null,
                            PositionAnalysis.NotesAt([account], reading.Key), nameAccounts: false)))
                    .ToList()
                    .AsReadOnly()))
            // An account with nothing recorded in the range would only add an empty entry to the legend
            .Where(s => s.Points.Count > 0)
            .ToList()
            .AsReadOnly();

        return new TimeSeriesChart(source.Title, periods.Start, periods.End, interval, series)
        {
            Subtitle = source.Subtitle,
            Pickers = [source.Picker]
        };
    }
}
