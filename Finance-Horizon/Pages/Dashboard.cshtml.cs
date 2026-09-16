using FH.Data.Models;
using Finance_Horizon.Models.Dashboard;
using Finance_Horizon.Models.InputModels;
using Finance_Horizon.Services.Dashboard;
using JC.Web.UI.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Finance_Horizon.Pages;

/// <summary>
/// The signed-in account home. Deliberately carries no authorisation attribute: the application-wide
/// fallback policy in Program.cs already requires an authenticated user for anything that does not
/// opt out with [AllowAnonymous].
/// </summary>
/// <remarks>
/// Built from the panels the user chose, or the default layout where they have chosen none. Each panel shows one thing
/// at its own defaults, so the page stays a statement rather than becoming a second Reports section: what a user picks
/// is which panels appear, never how each one is sliced.
/// <para>
/// The editor works on what is stored and nothing else. Someone who has built nothing edits an empty dashboard rather
/// than a copy of the default they never asked for, and removing the last panel gives the default back.
/// </para>
/// </remarks>
public class DashboardModel : PageModel
{
    /// <summary>The one route value that opens the editor. Anything else, including nothing, is the ordinary view.</summary>
    public const string CustomiseMode = "customise";

    private readonly DashboardLayoutService _layout;
    private readonly DashboardCustomiseService _customise;
    private readonly PanelCatalogue _catalogue;

    public DashboardModel(DashboardLayoutService layout,
        DashboardCustomiseService customise,
        PanelCatalogue catalogue)
    {
        _layout = layout;
        _customise = customise;
        _catalogue = catalogue;
    }

    /// <summary>The dashboard as it is drawn, already resolved and built.</summary>
    public DashboardLayout Layout { get; private set; } = new([], IsDefault: true);

    /// <summary>Whether the editor is open.</summary>
    public bool IsCustomising { get; private set; }

    public async Task OnGetAsync(string? mode)
    {
        IsCustomising = IsCustomiseMode(mode);
        Layout = IsCustomising
            ? await _layout.GetStoredLayout()
            : await _layout.GetLayout();
    }

    /// <remarks>A new row changes which rows there are, so the whole grid is redrawn rather than one row.</remarks>
    public async Task<IActionResult> OnPostAddPanelAsync(ushort? row, string? target, PanelSpan span)
        => await Act(async modelState =>
        {
            if (Resolve(target, modelState) is not { } resolved)
                return false;

            return await _customise.TryAddPanel(row, resolved, span, modelState);
        }, row);

    public async Task<IActionResult> OnPostChangeTargetAsync(ushort row, ushort column, string? target)
        => await Act(async modelState =>
        {
            if (Resolve(target, modelState) is not { } resolved)
                return false;

            return await _customise.TryChangePanelTarget(new PanelKey(row, column), resolved, modelState);
        }, row);

    /// <remarks>
    /// The filter binds without a prefix, exactly as a report's own filter form posts it, so the panel's settings and
    /// the report's filter stay one shape.
    /// </remarks>
    public async Task<IActionResult> OnPostSetOptionsAsync(ushort row, ushort column, ReportFilterInput input)
        => await Act(modelState => _customise.TrySetOptions(new PanelKey(row, column), input, modelState), row);

    public async Task<IActionResult> OnPostSetSpanAsync(ushort row, ushort column, PanelSpan span)
        => await Act(modelState => _customise.TrySetSpan(new PanelKey(row, column), span, modelState), row);

    /// <remarks>
    /// Removing the last panel in a row takes the row with it, so which rows there are has changed and the grid is
    /// redrawn. <see cref="Fragment"/> settles that by looking for the row afterwards rather than by predicting it.
    /// </remarks>
    public async Task<IActionResult> OnPostDeletePanelAsync(ushort row, ushort column)
        => await Act(modelState => _customise.TryDeletePanel(new PanelKey(row, column), modelState), row);

    #region Private Methods

    private static bool IsCustomiseMode(string? mode)
        => string.Equals(mode, CustomiseMode, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Runs one edit, then answers with the part of the page that changed.
    /// </summary>
    /// <param name="row">The row the edit was aimed at, or null where it was aimed at the dashboard as a whole.</param>
    /// <remarks>
    /// The editor posts through <c>wwwroot/js/dashboard.js</c>, which swaps in what comes back rather than reloading:
    /// a whole page would rebuild and redraw every panel to change one. Without that script the form posts normally and
    /// is answered with a redirect, so the editor still works, it just costs a page load.
    /// <para>
    /// A refusal answers with its reason as plain text rather than with markup, so the user is told which edit failed
    /// and why. Redirecting instead would lose the message with it.
    /// </para>
    /// </remarks>
    private async Task<IActionResult> Act(Func<ModelStateWrapper, Task<bool>> edit, ushort? row)
    {
        var modelState = new ModelStateWrapper(ModelState, ignorePrefix: true);
        var isFetch = Request.Headers.XRequestedWith == "fetch";

        if (!await edit(modelState))
        {
            if (!isFetch)
            {
                IsCustomising = true;
                Layout = await _layout.GetStoredLayout();
                return Page();
            }

            var reason = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .FirstOrDefault();

            return BadRequest(reason ?? "That change could not be made.");
        }

        return isFetch
            ? await Fragment(row)
            : RedirectToPage(new { mode = CustomiseMode });
    }

    /// <summary>
    /// The row the edit changed, or the whole grid where it changed which rows there are.
    /// </summary>
    /// <remarks>
    /// Decided by looking for the row afterwards rather than by predicting it, so adding a row and emptying one both
    /// fall out of the same check without either being special-cased.
    /// </remarks>
    private async Task<IActionResult> Fragment(ushort? row)
    {
        var layout = await _layout.GetStoredLayout();

        if (row is { } wanted && layout.Rows.FirstOrDefault(r => r.Row == wanted) is { } found)
            return Partial("Dashboard/_PanelRow", new DashboardRowView(found, IsCustomising: true, IsRefresh: true));

        return Partial("Dashboard/_DashboardGrid",
            new DashboardGridView(layout, IsCustomising: true, IsRefresh: true));
    }

    /// <summary>
    /// What a posted target names, or null with the reason where it names nothing.
    /// </summary>
    /// <remarks>
    /// Read back through the catalogue rather than parsed, so a form can only ever send something that exists.
    /// </remarks>
    private PanelTarget? Resolve(string? target, ModelStateWrapper modelState)
    {
        if (_catalogue.FindByToken(target) is { } entry)
            return new PanelTarget(entry.Kind, entry.TargetId);

        modelState.AddModelError(string.Empty, "That is not something that can be shown on your dashboard.");
        return null;
    }

    #endregion
}
