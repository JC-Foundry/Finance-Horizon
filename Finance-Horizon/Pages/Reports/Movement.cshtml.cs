using Finance_Horizon.Models.Reports;
using Finance_Horizon.Pages.Shared;
using Finance_Horizon.Services.Reports;

namespace Finance_Horizon.Pages.Reports;

/// <summary>
/// How each kind of money has moved: month to month, and against the same months in earlier years.
/// </summary>
public class MovementModel : ReportPageModel
{
    public MovementModel(ReportService reports)
        : base(reports)
    {
    }

    public override ReportPage ReportPage => ReportPages.Movement;
}
