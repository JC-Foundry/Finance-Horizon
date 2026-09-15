using Finance_Horizon.Models.Reports;
using Finance_Horizon.Pages.Shared;
using Finance_Horizon.Services.Reports;

namespace Finance_Horizon.Pages.Reports;

/// <summary>
/// Where each kind of money is heading over the coming months.
/// </summary>
public class ProjectionsModel : ReportPageModel
{
    public ProjectionsModel(ReportService reports)
        : base(reports)
    {
    }

    public override ReportPage ReportPage => ReportPages.Projections;
}
