using FH.Data.Models;
using Finance_Horizon.Helpers.Dashboard;
using Finance_Horizon.Models.Dashboard;
using Finance_Horizon.Models.Reports;
using Finance_Horizon.Services.Reports;
using Finance_Horizon.Services.Verdicts;
using JC.Core.Models;

namespace Finance_Horizon.Services.Dashboard;

/// <summary>
/// A user's dashboard, resolved and built: rows of panels that are known to be drawable.
/// </summary>
/// <remarks>
/// The page never sees a stored panel. It gets rows, and each panel already holds the report, answer or tiles it shows,
/// so there is nowhere for the page to have to cope with a target that has gone or with a user who has configured
/// nothing. Both of those are settled here, once.
/// <para>
/// Everything is built eagerly, which for a dashboard of several reports is several reports built per request. They all
/// read the positions and commitments caches rather than the database, and the questions share one set of signal
/// findings, so the cost is memory rather than round trips.
/// </para>
/// </remarks>
public class DashboardLayoutService
{
    private readonly DashboardService _dashboard;
    private readonly PanelCatalogue _catalogue;
    private readonly ReportService _reports;
    private readonly VerdictService _verdicts;
    private readonly TrendService _trend;
    private readonly IUserInfo _userInfo;

    // The tiles are the same wherever they appear, so a layout holding two of them measures once
    private IReadOnlyList<DirectionTile>? _tiles;

    public DashboardLayoutService(DashboardService dashboard,
        PanelCatalogue catalogue,
        ReportService reports,
        VerdictService verdicts,
        TrendService trend,
        IUserInfo userInfo)
    {
        _dashboard = dashboard;
        _catalogue = catalogue;
        _reports = reports;
        _verdicts = verdicts;
        _trend = trend;
        _userInfo = userInfo;
    }

    /// <summary>The user's dashboard, or the default one where they have not built their own.</summary>
    public Task<DashboardLayout> GetLayout() => Build(useDefault: true);

    /// <summary>
    /// Only what the user has actually stored, which is what the editor works on.
    /// </summary>
    /// <remarks>
    /// The default is drawn, never stored, so someone who has built nothing edits an empty dashboard rather than a copy
    /// of the default they did not ask for. It is also what makes deleting the last panel restore the default: with
    /// nothing stored there is nothing of their own to show.
    /// </remarks>
    public Task<DashboardLayout> GetStoredLayout() => Build(useDefault: false);

    private async Task<DashboardLayout> Build(bool useDefault)
    {
        var stored = await _dashboard.GetDashboardPanelsAsync(true);
        var isDefault = useDefault && stored.Count == 0;
        var panels = isDefault ? DashboardDefaults.Panels(_userInfo.UserId) : stored;

        var rows = new List<DashboardRow>();

        foreach (var row in panels.GroupBy(p => p.Row).OrderBy(g => g.Key))
        {
            var views = new List<DashboardPanelView>();

            foreach (var panel in row.OrderBy(p => p.Column))
                if (await TryBuild(panel) is { } view)
                    views.Add(view);

            // A row whose panels have all gone is not drawn as an empty row
            if (views.Count > 0)
                rows.Add(new DashboardRow(row.Key, views.AsReadOnly()));
        }

        return new DashboardLayout(rows.AsReadOnly(), isDefault);
    }

    /// <summary>
    /// A panel ready to draw, or null where it cannot be.
    /// </summary>
    /// <remarks>
    /// Null where the target no longer resolves, which is left out rather than taking the page down. Edit mode is where
    /// a panel pointing at nothing is worth saying something about.
    /// </remarks>
    private async Task<DashboardPanelView?> TryBuild(DashboardPanel panel)
    {
        if (_catalogue.Find(panel) is not { } entry)
            return null;

        var view = new DashboardPanelView(new PanelKey(panel.Row, panel.Column), panel.Span, entry);

        return entry.Kind switch
        {
            // Built from what the panel was pinned to. The report service checks every value against the report's own
            // definition and falls back where it does not fit, so a stored range a report no longer offers reverts to
            // the default rather than breaking the panel.
            PanelKind.Report => await _reports.TryBuild(
                    PanelOptionsHelper.ToFilter(panel.TargetId!, panel.Options)) is { } report
                ? view with { Report = report }
                : null,
            PanelKind.Verdict => await _verdicts.Answer(panel.TargetId!) is { } answer
                ? view with { Verdict = answer }
                : null,
            PanelKind.Trend => view with { Tiles = _tiles ??= await _trend.GetTiles() },
            _ => null
        };
    }
}
