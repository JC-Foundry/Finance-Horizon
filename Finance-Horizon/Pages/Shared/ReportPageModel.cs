using Finance_Horizon.Models.InputModels;
using Finance_Horizon.Models.Reports;
using Finance_Horizon.Services.Reports;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Finance_Horizon.Pages.Shared;

/// <summary>
/// Every page of reports' model, so a page only says which page it is.
/// </summary>
/// <remarks>
/// The page draws each of its reports with their defaults. From then on each report refreshes on its own: changing a
/// filter posts that report's filter to <see cref="OnPostReportAsync"/>, which answers with the report alone, so
/// filters never reach the page's address.
/// </remarks>
public abstract class ReportPageModel : PageModel
{
    /// <summary>The partial every report is drawn with, on a whole page or on its own.</summary>
    public const string ReportPartial = "Reports/_Report";

    private readonly ReportService _reports;

    protected ReportPageModel(ReportService reports)
    {
        _reports = reports;
    }

    /// <summary>Which page of reports this is.</summary>
    public abstract ReportPage ReportPage { get; }

    /// <summary>The page's reports, each built with its defaults.</summary>
    public IReadOnlyList<ReportResult> Reports { get; private set; } = [];

    public async Task OnGetAsync()
    {
        var reports = new List<ReportResult>();
        foreach (var reportId in ReportPage.ReportIds)
            if (await _reports.TryBuild(reportId) is { } report)
                reports.Add(report);

        Reports = reports.AsReadOnly();
    }

    /// <summary>
    /// Rebuilds one of the page's reports from its posted filter, and answers with that report alone.
    /// </summary>
    /// <remarks>
    /// A report that is not on this page is refused, so no page can be used to build every report there is.
    /// </remarks>
    public async Task<IActionResult> OnPostReportAsync(ReportFilterInput input)
    {
        if (!ReportPage.ReportIds.Contains(input.ReportId, StringComparer.OrdinalIgnoreCase))
            return NotFound();

        var report = await _reports.TryBuild(input);
        return report is null
            ? NotFound()
            : Partial(ReportPartial, new ReportView(report, IsRefresh: true));
    }
}
