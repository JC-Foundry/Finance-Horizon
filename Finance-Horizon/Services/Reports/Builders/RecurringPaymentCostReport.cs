using Finance_Horizon.Abstractions;
using Finance_Horizon.Enums;
using Finance_Horizon.Enums.Reports;
using Finance_Horizon.Helpers.Reports;
using Finance_Horizon.Models.Reports;

namespace Finance_Horizon.Services.Reports.Builders;

/// <summary>
/// Report 6: what recurring payments cost over time, stacked into what is committed in all.
/// </summary>
/// <remarks>
/// The leading indicator: what is contracted to happen, rather than what has already happened to a balance. Prices step
/// on the day they changed, and a cancelled payment stops on the day it was deleted. Runs up to today rather than the
/// open window, since prices are known to the day and are not recorded in snapshots.
/// </remarks>
public class RecurringPaymentCostReport : IReportBuilder
{
    private const string CancelledOption = "cancelled";
    private const string ShowCancelled = "show";
    private const string HideCancelled = "hide";

    private readonly CommitmentsCache _commitments;

    public RecurringPaymentCostReport(CommitmentsCache commitments)
    {
        _commitments = commitments;
    }

    public ReportDefinition Definition { get; } = new(
        ReportIdDictionary.RecurringPaymentCost,
        "Recurring payment cost over time",
        "What am I committed to paying, and is it creeping up?",
        "bi bi-layers",
        ReportSubject.Accounts | ReportSubject.RecurringPayments,
        ReportRange.All,
        ReportRange.TwelveMonths)
    {
        Options =
        [
            new ReportOption(CancelledOption, "Cancelled",
                [new ReportChoice(ShowCancelled, "Show cancelled"), new ReportChoice(HideCancelled, "Hide cancelled")],
                ShowCancelled)
        ]
    };

    public async Task<IReadOnlyList<ReportBlock>> Build(ReportFilter filter)
    {
        var data = await _commitments.Get();
        var range = filter.RequiredRange;
        var today = DateTime.Today;

        // Counted back from this month rather than the open window, since the chart runs to today
        var from = range.GetPeriods(today).Start;
        var unit = range.Kind == ReportRangeKind.Months ? CommitmentUnit.Monthly : CommitmentUnit.Yearly;

        var payments = CommitmentAnalysis.SelectPayments(data, filter,
            includeCancelled: filter.Options[CancelledOption] == ShowCancelled);

        var aligned = CommitmentAnalysis.AlignChanges(
            payments.Select(p => CommitmentAnalysis.Timeline(p, unit)).ToList(), from, today);

        // No colour of its own: payments are told apart by the chart's palette
        var series = payments
            .Select((payment, i) => new ReportSeries(payment.Name, TimeSeriesStyle.StackedStepArea, aligned[i]
                .Select(point => new ReportPoint(point.Key, point.Value,
                    ReportTooltips.CommitmentLines(point.Key, point.Value, unit, payment)))
                .ToList()
                .AsReadOnly()))
            // A payment that cost nothing anywhere in the range would only add an empty layer to the stack and the legend
            .Where(s => s.Points.Any(p => p.Value != 0))
            .ToList()
            .AsReadOnly();

        return
        [
            new TimeSeriesChart(unit == CommitmentUnit.Monthly ? "Monthly cost" : "Yearly cost", from, today, range.Kind,
                series)
            {
                ValueAxisFromZero = true,
                Pickers = [CommitmentPickers.Accounts(data, filter), CommitmentPickers.Payments(data, filter)]
            }
        ];
    }
}
