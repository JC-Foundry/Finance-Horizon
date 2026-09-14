using Finance_Horizon.Models.Reports;
using Finance_Horizon.Pages.Shared;
using Finance_Horizon.Services.Reports;

namespace Finance_Horizon.Pages.Reports.RecurringPayments;

/// <summary>
/// What recurring payments cost: over time, and where today's total goes.
/// </summary>
/// <remarks>
/// A hyphenated folder rather than a single page, so the address reads recurring-payments, as Settings' does.
/// </remarks>
public class IndexModel : ReportPageModel
{
    public IndexModel(ReportService reports)
        : base(reports)
    {
    }

    public override ReportPage ReportPage => ReportPages.RecurringPayments;
}
