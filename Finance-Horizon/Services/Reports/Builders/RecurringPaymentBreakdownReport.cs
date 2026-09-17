using Finance_Horizon.Abstractions;
using Finance_Horizon.Enums;
using Finance_Horizon.Enums.Reports;
using Finance_Horizon.Helpers.Reports;
using Finance_Horizon.Models.Reports;

namespace Finance_Horizon.Services.Reports.Builders;

/// <summary>
/// Report 7: what the recurring payments running today add up to, and where that total goes.
/// </summary>
/// <remarks>
/// Today only, so the report offers no range, and the one report useful from the first day: it needs prices, not months
/// of snapshots. A cancelled payment costs nothing today, so it never appears.
/// </remarks>
public class RecurringPaymentBreakdownReport : IReportBuilder
{
    private const string ViewOption = "view";
    private const string DoughnutView = "doughnut";
    private const string BarsView = "bars";

    private const string UnitOption = "unit";
    private const string MonthlyUnit = "monthly";
    private const string YearlyUnit = "yearly";

    private readonly CommitmentsCache _commitments;

    public RecurringPaymentBreakdownReport(CommitmentsCache commitments)
    {
        _commitments = commitments;
    }

    public ReportDefinition Definition { get; } = new(
        ReportIdDictionary.RecurringPaymentBreakdown,
        "Recurring payment breakdown",
        "Where does the money I am committed to go?",
        "bi bi-pie-chart",
        ReportSubject.Accounts,
        [],
        null)
    {
        Options =
        [
            new ReportOption(ViewOption, "View",
                [new ReportChoice(DoughnutView, "Doughnut"), new ReportChoice(BarsView, "Bars")],
                DoughnutView),
            new ReportOption(UnitOption, "Cost",
                [new ReportChoice(MonthlyUnit, "Monthly"), new ReportChoice(YearlyUnit, "Yearly")],
                MonthlyUnit)
        ]
    };

    public async Task<IReadOnlyList<ReportBlock>> Build(ReportFilter filter)
    {
        var data = await _commitments.Get();
        var today = DateTime.Today;

        var unit = filter.Options[UnitOption] == YearlyUnit ? CommitmentUnit.Yearly : CommitmentUnit.Monthly;
        var style = filter.Options[ViewOption] == BarsView ? CategoryStyle.Bar : CategoryStyle.Doughnut;

        var costs = new List<(CommitmentPayment Payment, decimal Cost)>();
        foreach (var payment in CommitmentAnalysis.SelectPayments(data, filter, includeCancelled: false))
            if (CommitmentAnalysis.Timeline(payment, unit).ValueOn(today) is { } cost && cost > 0)
                costs.Add((payment, cost));

        // Commitments are one kind of money, so their total is legitimate
        var total = costs.Sum(c => c.Cost);

        var slices = costs
            .OrderByDescending(c => c.Cost)
            .ThenBy(c => c.Payment.Name, StringComparer.CurrentCulture)
            .Select(c => new ReportSlice(c.Payment.Name, c.Cost)
            {
                Tooltip = ReportTooltips.SliceLines(c.Cost, total, unit, CommitmentAnalysis.RateOn(c.Payment, today),
                    c.Payment.Occurrence)
            })
            .ToList()
            .AsReadOnly();

        return
        [
            new CategoryChart("Committed today", style, slices)
            {
                Total = $"{total:C} {ReportTooltips.PerUnit(unit)}",
                Pickers = [CommitmentPickers.Accounts(data, filter)]
            }
        ];
    }
}
