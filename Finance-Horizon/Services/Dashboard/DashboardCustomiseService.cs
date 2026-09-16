using FH.Data.Models;
using Finance_Horizon.Helpers.Dashboard;
using Finance_Horizon.Models.Dashboard;
using Finance_Horizon.Models.InputModels;
using Finance_Horizon.Services.Reports;
using JC.Core.Models;
using JC.Core.Services.DataRepositories;
using JC.Web.UI.Helpers;

namespace Finance_Horizon.Services.Dashboard;

/// <summary>
/// Changing a user's dashboard: adding panels, retargeting them, resizing them and removing them.
/// </summary>
/// <remarks>
/// Panels are never reordered, so nothing here moves one. Moving a panel means changing what two panels point at, which
/// is <see cref="TryChangePanelTarget"/> twice.
/// <para>
/// The service owns what the table cannot: a row's columns never add up past <see cref="DashboardRow.ColumnLimit"/>, a
/// target always resolves in the catalogue, and a new panel takes the next column in its row rather than one the caller
/// picked. Every refusal says why, so a page can tell "that row is full" from "there is nothing there".
/// </para>
/// </remarks>
public class DashboardCustomiseService
{
    private readonly IRepositoryManager _repos;
    private readonly IUserInfo _userInfo;
    private readonly DashboardService _dashboard;
    private readonly PanelCatalogue _catalogue;
    private readonly ReportService _reports;

    public DashboardCustomiseService(IRepositoryManager repos,
        IUserInfo userInfo,
        DashboardService dashboard,
        PanelCatalogue catalogue,
        ReportService reports)
    {
        _repos = repos;
        _userInfo = userInfo;
        _dashboard = dashboard;
        _catalogue = catalogue;
        _reports = reports;
    }

    /// <summary>
    /// Adds a panel to a row, or to a new row of its own.
    /// </summary>
    /// <param name="row">The row to add to, or null for a new row after the last.</param>
    public async Task<bool> TryAddPanel(ushort? row, PanelTarget target, PanelSpan span,
        ModelStateWrapper modelState)
    {
        if (!TargetExists(target, modelState))
            return false;

        var panels = await _dashboard.GetDashboardPanelsAsync(true);

        var key = row is { } existingRow
            ? NextColumnIn(existingRow, panels, span, modelState)
            : new PanelKey(NextRow(panels), 0);

        if (key is null)
            return false;

        //The key is worked out from the panels just read, so a second submit of the same form would land on the same
        //position. The primary key is what refuses it, which is the right place for a race to be settled.
        await _repos.GetRepository<DashboardPanel>()
            .AddAsync(new DashboardPanel(new CreatePanel(key, target, span), _userInfo));
        return true;
    }

    /// <summary>Points an existing panel at something else, which is also how two panels swap places.</summary>
    public async Task<bool> TryChangePanelTarget(PanelKey key, PanelTarget target, ModelStateWrapper modelState)
    {
        if (!TargetExists(target, modelState))
            return false;

        if (await FindPanel(key, modelState) is not { } panel)
            return false;

        panel.Kind = target.Kind;
        panel.TargetId = target.Id;

        //What the panel was pinned to belonged to the report that is going away. The new one starts at its own
        //defaults, which its settings can then change.
        panel.Options = null;

        await _repos.GetRepository<DashboardPanel>()
            .UpdateAsync(panel);
        return true;
    }

    /// <summary>
    /// Pins a report panel to a range and to the report's own choices, or back to its defaults.
    /// </summary>
    /// <remarks>
    /// Only a report has anything to pin: a verdict and the trend tiles take no filter. What is stored has already been
    /// checked against the report's definition by <see cref="PanelOptionsHelper"/>, so nothing invalid reaches the
    /// column.
    /// </remarks>
    public async Task<bool> TrySetOptions(PanelKey key, ReportFilterInput input, ModelStateWrapper modelState)
    {
        if (await FindPanel(key, modelState) is not { } panel)
            return false;

        if (panel.Kind != PanelKind.Report || _catalogue.Find(panel) is null)
        {
            modelState.AddModelError(string.Empty, "That panel has no settings to change.");
            return false;
        }

        if (_reports.Find(panel.TargetId!) is not { } definition)
        {
            modelState.AddModelError(string.Empty, "That report is no longer available.");
            return false;
        }

        panel.Options = PanelOptionsHelper.Serialise(definition, input);

        await _repos.GetRepository<DashboardPanel>()
            .UpdateAsync(panel);
        return true;
    }

    /// <summary>
    /// Widens a panel to two columns, or narrows it back to one.
    /// </summary>
    /// <remarks>
    /// Looks like a property change and is really a layout change: widening is the one edit that can push a row past
    /// what it holds without anything being added to it.
    /// </remarks>
    public async Task<bool> TrySetSpan(PanelKey key, PanelSpan span, ModelStateWrapper modelState)
    {
        if (await FindPanel(key, modelState) is not { } panel)
            return false;

        if (panel.Span == span)
            return true;

        var others = (await _dashboard.GetDashboardPanelsAsync(true))
            .Where(p => p.Row == key.Row && p.Column != key.Column)
            .Sum(p => p.Span.Columns());

        if (others + span.Columns() > DashboardRow.ColumnLimit)
        {
            modelState.AddModelError(string.Empty,
                "There is not enough room in that row to widen this panel. Remove something from the row first.");
            return false;
        }

        panel.Span = span;

        await _repos.GetRepository<DashboardPanel>()
            .UpdateAsync(panel);
        return true;
    }

    /// <summary>
    /// Removes a panel.
    /// </summary>
    /// <remarks>
    /// A hard delete. A soft deleted panel would keep hold of its position, so nothing could take it and every read
    /// would have to filter the ghost out. Nothing renumbers afterwards: the gap it leaves is ordinary.
    /// </remarks>
    public async Task<bool> TryDeletePanel(PanelKey key, ModelStateWrapper modelState)
    {
        if (await FindPanel(key, modelState) is not { } panel)
            return false;

        await _repos.GetRepository<DashboardPanel>()
            .DeleteAsync(panel);
        return true;
    }

    #region Private Methods

    private async Task<DashboardPanel?> FindPanel(PanelKey key, ModelStateWrapper modelState)
    {
        var panel = await _dashboard.GetDashboardPanelAsync(key, false);
        if (panel == null)
            modelState.AddModelError(string.Empty, "That panel is no longer on your dashboard.");

        return panel;
    }

    private bool TargetExists(PanelTarget target, ModelStateWrapper modelState)
    {
        if (_catalogue.Find(target.Kind, target.Id) is not null)
            return true;

        modelState.AddModelError(string.Empty, "That is not something that can be shown on your dashboard.");
        return false;
    }

    // One past the last row, so a new row always sits at the bottom
    private static ushort NextRow(IReadOnlyCollection<DashboardPanel> panels)
        => panels.Count == 0 ? (ushort)0 : (ushort)(panels.Max(p => p.Row) + 1);

    // One past the last column of the row, which is why deletions can leave gaps without anything having to close them
    private static PanelKey? NextColumnIn(ushort row, IReadOnlyCollection<DashboardPanel> panels, PanelSpan span,
        ModelStateWrapper modelState)
    {
        var inRow = panels.Where(p => p.Row == row).ToList();

        if (inRow.Sum(p => p.Span.Columns()) + span.Columns() > DashboardRow.ColumnLimit)
        {
            modelState.AddModelError(string.Empty, "That row is full. Add a new row, or remove something from it.");
            return null;
        }

        return new PanelKey(row, inRow.Count == 0 ? (ushort)0 : (ushort)(inRow.Max(p => p.Column) + 1));
    }

    #endregion
}
