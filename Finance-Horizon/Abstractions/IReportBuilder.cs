using Finance_Horizon.Models.Reports;

namespace Finance_Horizon.Abstractions;

/// <summary>Builds one report.</summary>
/// <remarks>
/// Reads cached report data rather than the database, so building is cheap enough to do on every request, and the
/// Dashboard can build the same blocks a report page does.
/// </remarks>
public interface IReportBuilder
{
    /// <summary>The report's entry in the catalogue.</summary>
    ReportDefinition Definition { get; }

    /// <summary>Builds the report for a filter already checked against <see cref="Definition"/>.</summary>
    Task<IReadOnlyList<ReportBlock>> Build(ReportFilter filter);
}
