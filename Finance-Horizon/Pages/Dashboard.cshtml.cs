using FH.Data.Models;
using Finance_Horizon.Models.Dashboard;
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

    public async Task<IActionResult> OnPostAddPanelAsync(ushort? row, string? target, PanelSpan span)
        => await Act(async modelState =>
        {
            if (Resolve(target, modelState) is not { } resolved)
                return false;

            return await _customise.TryAddPanel(row, resolved, span, modelState);
        });

    public async Task<IActionResult> OnPostChangeTargetAsync(ushort row, ushort column, string? target)
        => await Act(async modelState =>
        {
            if (Resolve(target, modelState) is not { } resolved)
                return false;

            return await _customise.TryChangePanelTarget(new PanelKey(row, column), resolved, modelState);
        });

    public async Task<IActionResult> OnPostSetSpanAsync(ushort row, ushort column, PanelSpan span)
        => await Act(modelState => _customise.TrySetSpan(new PanelKey(row, column), span, modelState));

    public async Task<IActionResult> OnPostDeletePanelAsync(ushort row, ushort column)
        => await Act(modelState => _customise.TryDeletePanel(new PanelKey(row, column), modelState));

    #region Private Methods

    private static bool IsCustomiseMode(string? mode)
        => string.Equals(mode, CustomiseMode, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Runs one edit, then either returns to the editor or draws it again with the reason it could not.
    /// </summary>
    /// <remarks>
    /// Redirecting on success rather than rendering, so a refresh does not repeat the edit. A refusal renders instead,
    /// since a redirect would lose the message with it.
    /// </remarks>
    private async Task<IActionResult> Act(Func<ModelStateWrapper, Task<bool>> edit)
    {
        var modelState = new ModelStateWrapper(ModelState, ignorePrefix: true);

        if (await edit(modelState))
            return RedirectToPage(new { mode = CustomiseMode });

        IsCustomising = true;
        Layout = await _layout.GetStoredLayout();
        return Page();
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
