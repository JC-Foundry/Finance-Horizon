using Finance_Horizon.Abstractions;
using Finance_Horizon.Enums.Reports;
using Finance_Horizon.Models.InputModels;
using Finance_Horizon.Models.Reports;

namespace Finance_Horizon.Services.Reports;

/// <summary>
/// Finds a report by its id, settles what it has been asked to show, and builds it.
/// </summary>
/// <remarks>
/// The registered builders are the catalogue. Each carries its own definition, so a report cannot be listed without
/// existing, or exist without being listed.
/// </remarks>
public class ReportService
{
    private readonly IReadOnlyDictionary<string, IReportBuilder> _builders;

    public ReportService(IEnumerable<IReportBuilder> builders)
    {
        var registered = builders.ToList();

        // Throws on a repeated id, which is a mistake in code rather than anything a request could cause
        _builders = registered.ToDictionary(b => b.Definition.Id, StringComparer.OrdinalIgnoreCase);
        Catalogue = registered.Select(b => b.Definition).ToList().AsReadOnly();
    }

    /// <summary>Every report there is, in the order the builders were registered.</summary>
    public IReadOnlyList<ReportDefinition> Catalogue { get; }

    /// <summary>A report's definition, or null where no report has that id.</summary>
    public ReportDefinition? Find(string reportId)
        => _builders.TryGetValue(reportId, out var builder) ? builder.Definition : null;

    /// <summary>Builds a report with every filter at its default, or returns null where no report has that id.</summary>
    public Task<ReportResult?> TryBuild(string reportId)
        => TryBuild(new ReportFilterInput { ReportId = reportId });

    /// <summary>
    /// Builds a report from a posted filter, or returns null where no report has that id.
    /// </summary>
    /// <remarks>
    /// Falls back rather than refusing. A filter only arrives from the report's own form, so anything it does not offer
    /// came from a hand-made request, and the report's own defaults beat an error.
    /// </remarks>
    public async Task<ReportResult?> TryBuild(ReportFilterInput input)
    {
        if (string.IsNullOrWhiteSpace(input.ReportId) || !_builders.TryGetValue(input.ReportId, out var builder))
            return null;

        var definition = builder.Definition;

        var range = ReportRange.TryParse(input.Range, out var requested) && definition.Offers(requested)
            ? requested
            : definition.DefaultRange;

        var options = definition.Options.ToDictionary(o => o.Key,
            o => input.Options.TryGetValue(o.Key, out var value) && o.Allows(value) ? value : o.DefaultValue);

        var filter = new ReportFilter(range,
            definition.Subject.HasFlag(ReportSubject.Accounts) ? Chosen(input.Accounts) : [],
            definition.Subject.HasFlag(ReportSubject.RecurringPayments) ? Chosen(input.Payments) : [],
            options.AsReadOnly());

        return new ReportResult(definition, filter, await builder.Build(filter));
    }

    private static IReadOnlyList<string> Chosen(IEnumerable<string> ids)
        => ids.Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct(StringComparer.Ordinal)
            .ToList()
            .AsReadOnly();
}
