using System.Globalization;
using Finance_Horizon.Abstractions;
using Finance_Horizon.Enums;
using Finance_Horizon.Enums.Reports;
using Finance_Horizon.Helpers.Reports;
using Finance_Horizon.Models.InputModels;
using Finance_Horizon.Models.Reports;

namespace Finance_Horizon.Services.Reports.Builders;

/// <summary>
/// Report 8e: where each kind of money is heading over the coming months, if things carry on as they are, and what
/// cancelling a recurring payment would change.
/// </summary>
/// <remarks>
/// Built on report 1: one chart per account type, drawing the total of its chosen accounts. The months up to the open
/// window are shown as recorded, then the projection runs on with a band either side of it. Every range ends at the open
/// window and a projection runs past it, so the report offers no range, and how far ahead is an option of its own.
/// <para>
/// Beneath each chart, the payments paid from its accounts can be switched on to be cancelled. The projection is then
/// drawn with what they would have cost kept, beside the projection without cancelling. See docs/design/projections.md.
/// </para>
/// </remarks>
public class ProjectionReport : IReportBuilder
{
    private const string HorizonOption = "horizon";

    // Recorded months shown before the open window, whatever the horizon
    private const int HistoryMonths = 3;

    // The projection without cancelling, beside a what-if, in a colour that stands back from the type's own
    private const string WithoutCancellingColour = "fg-muted";

    private const string NotEnoughRecorded = "Not enough has been recorded yet to project this forward.";
    private const string TogglesHeading = "What if you cancelled a payment?";
    private const string NoLinkedPayments = "No recurring payments are linked to these accounts.";
    private const string SavingAssumption = "This assumes you keep what each cancelled payment would have cost.";

    private readonly PositionsCache _positions;
    private readonly CommitmentsCache _commitments;

    public ProjectionReport(PositionsCache positions, CommitmentsCache commitments)
    {
        _positions = positions;
        _commitments = commitments;
    }

    public ReportDefinition Definition { get; } = new(
        ReportIdDictionary.Projection,
        "Projected account value",
        "Where is each kind of money heading if things carry on as they are?",
        "bi bi-graph-up-arrow",
        // The payments chosen are the ones switched on to be cancelled, rather than a narrowing of what is shown
        ReportSubject.Accounts | ReportSubject.RecurringPayments,
        [],
        null)
    {
        Options =
        [
            new ReportOption(HorizonOption, "Projection",
                [new ReportChoice("3", "3 months"), new ReportChoice("6", "6 months"), new ReportChoice("12", "12 months")],
                "6")
        ]
    };

    /// <summary>A running payment, what it costs a month as it stands, and what it costs in each month projected.</summary>
    private sealed record PaymentCosts(CommitmentPayment Payment, decimal MonthlyCost, IReadOnlyList<decimal> ByMonth);

    public async Task<IReadOnlyList<ReportBlock>> Build(ReportFilter filter)
    {
        var positions = await _positions.Get();
        var commitments = await _commitments.Get();
        var openWindow = positions.OpenWindow;
        var today = DateTime.Today;

        // Already checked against the option's choices, so it is always one of them
        var horizon = int.Parse(filter.Options[HorizonOption], CultureInfo.InvariantCulture);

        // Every payment still running that costs something within the months projected, which is every payment any chart
        // could offer to cancel
        var running = commitments.Payments
            .Where(p => !p.IsCancelled)
            .Select(p => new PaymentCosts(p,
                CommitmentAnalysis.RateAsItStands(p, today) is { } rate
                    ? CommitmentAnalysis.Equivalent(rate.Amount, p.Occurrence, CommitmentUnit.Monthly)
                    : 0,
                Enumerable.Range(1, horizon)
                    .Select(ahead => CommitmentAnalysis.MonthlyCost(p, openWindow.AddMonths(ahead)))
                    .ToList()
                    .AsReadOnly()))
            .Where(c => c.ByMonth.Any(cost => cost > 0))
            .ToList();

        var charts = TypeCharts.For(positions, filter)
            .Select(source => ChartFor(source, openWindow, horizon, running, filter.PaymentIds))
            .ToList();

        var blocks = new List<ReportBlock>();

        // Only where there is a list for it to explain. A payment linked to no account cannot say where its saving would go.
        var unlinked = running.Count(c => c.Payment.AccountId is null);
        if (unlinked > 0 && charts.Any(c => c.Toggles is not null))
            blocks.Add(new ReportMessage(unlinked == 1
                ? "1 recurring payment is not linked to an account, so it is not listed here."
                : $"{unlinked} recurring payments are not linked to an account, so they are not listed here."));

        blocks.AddRange(charts);
        return blocks.AsReadOnly();
    }

    private static TimeSeriesChart ChartFor(TypeChartSource source, DateTime openWindow, int horizon,
        IReadOnlyList<PaymentCosts> running, IReadOnlyList<string> cancelledIds)
    {
        var from = openWindow.AddMonths(-HistoryMonths);
        var total = PositionAnalysis.Total(source.Accounts);

        var start = ProjectionAnalysis.StartAt(source.Accounts, openWindow);
        var projection = start is null
            ? null
            : ProjectionAnalysis.Project(source.Accounts, start, horizon, source.CanFallBelowZero);

        // Where a projection is drawn, the open window is the figure it starts from rather than what was recorded, so the
        // recorded line and the projection join
        var recorded = SeriesAnalysis
            .AtReadings(total.Totals, Enumerable.Range(0, HistoryMonths + 1).Select(i => from.AddMonths(i)))
            .Values
            .Where(reading => projection is null || reading.Key < openWindow)
            .Select(reading => new ReportPoint(reading.Key, reading.Value,
                ReportTooltips.Lines(reading.Key, reading.Value, total.Coverage[reading.Key],
                    PositionAnalysis.NotesAt(source.Accounts, reading.Key), nameAccounts: true)))
            .ToList();

        ReportSeries? band = null;
        ReportSeries? withoutCancelling = null;
        ReportSeries? projected = null;
        ReportToggles? toggles = null;

        if (start is not null && projection is not null)
        {
            // No width at the open window, where nothing is uncertain yet
            var startPoint = new ReportPoint(openWindow, start.Value,
                ReportTooltips.ProjectionStartLines(start, total.Coverage.GetValueOrDefault(openWindow),
                    PositionAnalysis.NotesAt(source.Accounts, openWindow)))
            {
                Low = start.Value,
                High = start.Value
            };

            recorded.Add(startPoint);

            // The payments paid from this chart's accounts, largest first, and those switched on to be cancelled. Ids for
            // anything else, such as a payment on another type's account, are passed over.
            var accountIds = source.Accounts.Select(a => a.Id).ToHashSet();

            var linked = running
                .Where(c => c.Payment.AccountId is { } id && accountIds.Contains(id))
                .OrderByDescending(c => c.MonthlyCost)
                .ThenBy(c => c.Payment.Name, StringComparer.CurrentCulture)
                .ToList();

            var cancelled = linked.Where(c => cancelledIds.Contains(c.Payment.Id)).ToList();

            // A saving adds to a balance, and takes away from what is owed on a card. Otherwise the two work the same.
            var whatIf = cancelled.Count == 0
                ? null
                : ProjectionAnalysis.Project(source.Accounts, start, horizon, source.CanFallBelowZero,
                    Enumerable.Range(0, horizon)
                        .Select(i => cancelled.Sum(c => c.ByMonth[i]) * (source.IsRiseAnImprovement ? 1 : -1))
                        .ToList());

            // The what-if takes the band and the type's colour where there is one, and the projection without cancelling
            // steps back to a dashed line beside it
            var shownPoints = (whatIf ?? projection)
                .Select((month, i) => new ReportPoint(month.Month, month.Value,
                    ReportTooltips.ProjectedLines(month, whatIf is null ? null : projection[i]))
                {
                    Low = month.Low,
                    High = month.High
                })
                .Prepend(startPoint)
                .ToList()
                .AsReadOnly();

            band = new ReportSeries("High and low", TimeSeriesStyle.SplineRangeArea, shownPoints)
            {
                Colour = source.Colour,
                Emphasis = SeriesEmphasis.Faint
            };

            projected = new ReportSeries("Projected", TimeSeriesStyle.Spline, shownPoints)
            {
                Colour = source.Colour,
                IsProjected = true
            };

            if (whatIf is not null)
                withoutCancelling = new ReportSeries("Without cancelling", TimeSeriesStyle.Spline, projection
                    .Select(month => new ReportPoint(month.Month, month.Value,
                        ReportTooltips.WithoutCancellingLines(month)))
                    .Prepend(startPoint)
                    .ToList()
                    .AsReadOnly())
                {
                    Colour = WithoutCancellingColour,
                    IsProjected = true
                };

            toggles = TogglesFor(source, linked, cancelled, projection, whatIf);
        }

        // The band first, so every line is drawn over it
        var series = new List<ReportSeries>();

        if (band is not null)
            series.Add(band);

        series.Add(new ReportSeries("Recorded", TimeSeriesStyle.Spline, recorded.AsReadOnly()) { Colour = source.Colour });

        if (withoutCancelling is not null)
            series.Add(withoutCancelling);

        if (projected is not null)
            series.Add(projected);

        return new TimeSeriesChart(source.Title, from, openWindow.AddMonths(horizon), ReportRangeKind.Months,
            series.AsReadOnly())
        {
            Subtitle = source.Subtitle,
            ValueAxisFromZero = true,
            Pickers = [source.Picker],

            // Only beside months that were recorded. Where there are none, the chart's own empty state says so.
            Notice = projection is null && recorded.Count > 0 ? NotEnoughRecorded : null,

            // Only where there is a projection to change
            Toggles = toggles
        };
    }

    private static ReportToggles TogglesFor(TypeChartSource source, IReadOnlyList<PaymentCosts> linked,
        IReadOnlyList<PaymentCosts> cancelled, IReadOnlyList<ProjectedMonth> projection,
        IReadOnlyList<ProjectedMonth>? whatIf)
    {
        // Which account a payment is paid from only tells payments apart where the type has several
        var nameAccounts = source.OpenAccountCount > 1;

        var rows = linked
            .Select(c => new ReportToggle(c.Payment.Id, c.Payment.Name,
                $"{c.MonthlyCost:C} {ReportTooltips.PerUnit(CommitmentUnit.Monthly)}",
                nameAccounts ? c.Payment.AccountName : null))
            .ToList()
            .AsReadOnly();

        return new ReportToggles(TogglesHeading, nameof(ReportFilterInput.Payments), rows,
            cancelled.Select(c => c.Payment.Id).ToList().AsReadOnly(), NoLinkedPayments)
        {
            // The monthly figure adds up the costs as listed. The end figure is the gap between the two lines as drawn, so
            // it stays right where a line meets zero.
            Summary = whatIf is null
                ? null
                : ReportTooltips.CancellingSummary(cancelled.Count, cancelled.Sum(c => c.MonthlyCost),
                    whatIf[^1].Value - projection[^1].Value, whatIf[^1].Month, source.IsRiseAnImprovement),
            Note = SavingAssumption
        };
    }
}
