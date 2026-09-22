using FH.Data.Models;
using Finance_Horizon.Helpers;
using Finance_Horizon.Models.Dashboard;
using Finance_Horizon.Models.Reports;
using Finance_Horizon.Services.Reports;
using Finance_Horizon.Services.Verdicts;

namespace Finance_Horizon.Services.Dashboard;

/// <summary>
/// Everything that can be a panel, gathered from the catalogues it comes from.
/// </summary>
/// <remarks>
/// One list answering three questions at once: whether a stored panel's target is still real, what can be added, and
/// what to draw. Splitting those apart is how an editor and a renderer come to disagree about what exists.
/// <para>
/// Built once per request and held, since both catalogues behind it are fixed for the life of a request.
/// </para>
/// </remarks>
public class PanelCatalogue
{
    /// <summary>
    /// Reports whose range would suggest they want the width, but which read perfectly well narrow.
    /// </summary>
    /// <remarks>
    /// Unusual movements is two lists rather than a chart, and the breakdown is a doughnut, which is as legible small
    /// as large.
    /// </remarks>
    private static readonly IReadOnlySet<string> NarrowReports = new HashSet<string>(StringComparer.Ordinal)
    {
        ReportIdDictionary.UnusualMovements,
        ReportIdDictionary.RecurringPaymentBreakdown
    };

    /// <summary>Questions carry no icon of their own, so they share the one the section is known by.</summary>
    private const string VerdictIcon = "bi bi-patch-question";

    private readonly ReportService _reports;
    private readonly VerdictService _verdicts;

    private IReadOnlyList<PanelEntry>? _all;

    public PanelCatalogue(ReportService reports, VerdictService verdicts)
    {
        _reports = reports;
        _verdicts = verdicts;
    }

    /// <summary>Everything that can be a panel: the trend tiles, then every report, then every question.</summary>
    public IReadOnlyList<PanelEntry> All => _all ??= Build();

    /// <summary>What a target is, or null where nothing by that name exists any more.</summary>
    public PanelEntry? Find(PanelKind kind, string? targetId)
        => All.FirstOrDefault(e => e.Kind == kind
                                   && string.Equals(e.TargetId, targetId, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// What a stored panel shows, or null where its target no longer resolves.
    /// </summary>
    /// <remarks>
    /// A trend panel always resolves. It was stored with no id at all before the rows had one, and an id naming a row
    /// that has since gone would resolve to nothing, so both read as the direction row rather than leaving the panel
    /// out of the layout with nothing said about why.
    /// </remarks>
    public PanelEntry? Find(DashboardPanel panel)
        => panel.Kind == PanelKind.Trend
            ? Find(PanelKind.Trend, TrendRows.For(panel.TargetId).Id)
            : Find(panel.Kind, panel.TargetId);

    /// <summary>
    /// What a posted <see cref="PanelEntry.Token"/> names, or null where it names nothing.
    /// </summary>
    /// <remarks>
    /// Matched against the catalogue rather than parsed into a kind and an id, so anything a form sends that is not one
    /// of these is refused by not being found, with no parsing to get wrong.
    /// </remarks>
    public PanelEntry? FindByToken(string? token)
        => string.IsNullOrWhiteSpace(token)
            ? null
            : All.FirstOrDefault(e => string.Equals(e.Token, token, StringComparison.Ordinal));

    private IReadOnlyList<PanelEntry> Build()
    {
        // Each row is its own panel, so one can sit at the top of a dashboard and another further down, or be left off
        var entries = TrendRows.All
            .Select(row => new PanelEntry(PanelKind.Trend, row.Id, row.Title, row.Question, row.Icon, PanelSpan.Auto,
                NavHelper.VerdictsPage))
            .ToList();

        entries.AddRange(_reports.Catalogue.Select(definition =>
            new PanelEntry(PanelKind.Report, definition.Id, definition.Title, definition.Question, definition.Icon,
                PreferredSpanFor(definition), PageFor(definition.Id))));

        entries.AddRange(_verdicts.Catalogue.Select(definition =>
            new PanelEntry(PanelKind.Verdict, definition.Id, definition.Question, definition.Judging, VerdictIcon,
                PanelSpan.Auto, NavHelper.VerdictsPage)));

        return entries.AsReadOnly();
    }

    // A report reading months across a chart is easier to follow given two columns; one with no range, or one that
    // draws lists rather than a series, is not
    private static PanelSpan PreferredSpanFor(ReportDefinition definition)
        => definition.HasRange && !NarrowReports.Contains(definition.Id) ? PanelSpan.Wide : PanelSpan.Auto;

    private static string? PageFor(string reportId)
        => ReportPages.All.FirstOrDefault(p => p.ReportIds.Contains(reportId))?.Page;
}
