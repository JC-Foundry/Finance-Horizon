using Finance_Horizon.Models.Reports;
using Finance_Horizon.Services.Reports;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Finance_Horizon.Pages;

/// <summary>
/// The signed-in account home. Deliberately carries no authorisation attribute: the application-wide
/// fallback policy in Program.cs already requires an authenticated user for anything that does not
/// opt out with [AllowAnonymous].
/// </summary>
/// <remarks>
/// Carries the verdict: whether each kind of money is rising, flat or falling. Nothing here is configurable, so the
/// page takes no filters and never refreshes a part of itself.
/// </remarks>
public class DashboardModel : PageModel
{
    private readonly VerdictService _verdict;

    public DashboardModel(VerdictService verdict)
    {
        _verdict = verdict;
    }

    /// <summary>A direction for each type the user has open accounts of.</summary>
    public IReadOnlyList<DirectionTile> Tiles { get; private set; } = [];

    public async Task OnGetAsync()
    {
        Tiles = await _verdict.GetTiles();
    }
}
