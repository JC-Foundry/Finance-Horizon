using Finance_Horizon.Models.Reports;
using Finance_Horizon.Services.Reports;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Finance_Horizon.Pages.Reports;

/// <summary>
/// The Reports overview: the catalogue.
/// </summary>
/// <remarks>
/// It lists every page of reports and the questions each report answers, and summarises nothing itself, as the
/// information architecture sets out.
/// </remarks>
public class IndexModel : PageModel
{
    private readonly ReportService _reports;

    public IndexModel(ReportService reports)
    {
        _reports = reports;
    }

    /// <summary>Every page of reports, in rail order, with the reports on it.</summary>
    public IReadOnlyList<(ReportPage Page, IReadOnlyList<ReportDefinition> Reports)> Pages { get; private set; } = [];

    public void OnGet()
    {
        Pages = ReportPages.All
            .Select(page => (page, (IReadOnlyList<ReportDefinition>)page.ReportIds
                .Select(_reports.Find)
                .OfType<ReportDefinition>()
                .ToList()
                .AsReadOnly()))
            .ToList()
            .AsReadOnly();
    }
}
