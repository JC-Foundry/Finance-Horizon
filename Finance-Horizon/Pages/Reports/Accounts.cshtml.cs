using Finance_Horizon.Models.Reports;
using Finance_Horizon.Pages.Shared;
using Finance_Horizon.Services.Reports;

namespace Finance_Horizon.Pages.Reports;

/// <summary>
/// Where accounts stand: the total of each type, and each account on its own.
/// </summary>
public class AccountsModel : ReportPageModel
{
    public AccountsModel(ReportService reports)
        : base(reports)
    {
    }

    public override ReportPage ReportPage => ReportPages.Accounts;
}
