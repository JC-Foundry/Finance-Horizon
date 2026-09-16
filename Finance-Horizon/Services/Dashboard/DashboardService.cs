using FH.Data.Models;
using JC.Core.Services.DataRepositories;
using Microsoft.EntityFrameworkCore;

namespace Finance_Horizon.Services.Dashboard;

/// <summary>
/// The panels a user's dashboard is built from, as stored.
/// </summary>
/// <remarks>
/// Reads only, and reads them raw: resolving a panel against the catalogue and building what it shows is
/// <see cref="DashboardLayoutService"/>'s job, and changing them is <see cref="DashboardCustomiseService"/>'s. Every
/// query is scoped to the signed-in user by the ownership filter, so nothing here filters by owner itself.
/// </remarks>
public class DashboardService
{
    private readonly IRepositoryManager _repos;

    public DashboardService(IRepositoryManager repos)
    {
        _repos = repos;
    }

    private IQueryable<DashboardPanel> GetDashboardPanels(bool asNoTracking)
    {
        var query = _repos.GetRepository<DashboardPanel>()
            .AsQueryable();

        if (asNoTracking)
            query = query.AsNoTracking();

        return query;
    }

    /// <summary>Every panel, in the order a dashboard draws them.</summary>
    internal async Task<List<DashboardPanel>> GetDashboardPanelsAsync(bool asNoTracking)
        => await GetDashboardPanels(asNoTracking)
            .OrderBy(p => p.Row)
            .ThenBy(p => p.Column)
            .ToListAsync();

    /// <summary>One panel by where it sits, or null where nothing sits there.</summary>
    /// <remarks>Unordered: a position holds one panel, so there is nothing to order.</remarks>
    internal async Task<DashboardPanel?> GetDashboardPanelAsync(PanelKey key, bool asNoTracking)
        => await GetDashboardPanels(asNoTracking)
            .FirstOrDefaultAsync(p => p.Row == key.Row && p.Column == key.Column);
}
