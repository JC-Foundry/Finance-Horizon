using Finance_Horizon.Abstractions;
using Finance_Horizon.Enums.Reports;
using Finance_Horizon.Helpers.Reports;
using Finance_Horizon.Models.Reports;

namespace Finance_Horizon.Services.Reports.Builders;

/// <summary>
/// Report 8c: movements that were not normal, for each account and for each type's total.
/// </summary>
/// <remarks>
/// Judged a month at a time whatever the range, which only decides how far back to look: a movement is set against the
/// twelve months before it, and a yearly range simply lists more months. An unusual movement may be perfectly genuine,
/// so it is never presented as a mistake.
/// </remarks>
public class UnusualMovementsReport : IReportBuilder
{
    // How far from its usual movement a month has to be to stand out, in standard deviations of the movements before it
    private const decimal UnusualDeviations = SeriesAnalysis.UnusualDeviations;

    private readonly PositionsCache _positions;

    public UnusualMovementsReport(PositionsCache positions)
    {
        _positions = positions;
    }

    public ReportDefinition Definition { get; } = new(
        ReportIdDictionary.UnusualMovements,
        "Unusual movements",
        "What happened that was not normal?",
        "bi bi-exclamation-diamond",
        ReportSubject.Accounts,
        ReportRange.All,
        ReportRange.TwelveMonths);

    public async Task<IReadOnlyList<ReportBlock>> Build(ReportFilter filter)
    {
        var data = await _positions.Get();
        var periods = filter.RequiredRange.GetPeriods(data.OpenWindow);

        // Every month the range covers, each set against the twelve before it, so the movements start that much earlier
        var firstMonth = periods.Start.AddMonths(1);
        var spans = SeriesAnalysis.MonthlySpans(firstMonth.AddMonths(-SeriesAnalysis.WobbleBaselineMonths), periods.End);

        return TypeCharts.For(data, filter)
            .Select(ReportBlock (source) => ListsFor(source, spans, firstMonth, periods.End))
            .ToList()
            .AsReadOnly();
    }

    private static ReportLists ListsFor(TypeChartSource source, IReadOnlyList<ReportSpan> spans, DateTime from,
        DateTime to)
    {
        var accountEntries = source.Accounts
            .SelectMany(account => SeriesAnalysis
                .FlagUnusual(SeriesAnalysis.Movements(account.Snapshots, spans), from, to, UnusualDeviations)
                .Select(unusual => EntryFor(unusual, account.Name,
                    PositionAnalysis.NotesAt([account], unusual.Movement.Span.To), nameAccounts: false, source)))
            .OrderByDescending(entry => entry.Month)
            .ThenBy(entry => entry.Label, StringComparer.CurrentCulture)
            .ToList()
            .AsReadOnly();

        var total = PositionAnalysis.Total(source.Accounts);
        var totalLabel = $"{source.Title} total";

        // Already newest first
        var totalEntries = SeriesAnalysis
            .FlagUnusual(SeriesAnalysis.Movements(total.Totals, spans), from, to, UnusualDeviations)
            .Select(unusual => EntryFor(unusual, totalLabel,
                PositionAnalysis.NotesAt(source.Accounts, unusual.Movement.Span.To), nameAccounts: true, source))
            .ToList()
            .AsReadOnly();

        return new ReportLists(source.Title,
        [
            new ReportList("Accounts", "No account moved unusually in this range.", accountEntries),
            new ReportList(totalLabel, $"The {source.Title.ToLowerInvariant()} total moved as usual in this range.",
                totalEntries)
        ])
        {
            Subtitle = source.Subtitle,
            Pickers = [source.Picker]
        };
    }

    private static ReportListEntry EntryFor(UnusualMovement unusual, string label, IEnumerable<ReportNote> notes,
        bool nameAccounts, TypeChartSource source)
    {
        var movement = unusual.Movement;

        return new ReportListEntry(movement.Span.To, label, ReportTooltips.Signed(movement.Change),
            [
                $"From {movement.From:C} to {movement.To:C}",
                $"Usually between {unusual.UsualLow:C} and {unusual.UsualHigh:C} a month"
            ],
            notes.Select(note => ReportTooltips.NoteLine(note, nameAccounts)).ToList().AsReadOnly())
        {
            Colour = source.ColourOfChange(movement.Change)
        };
    }
}
