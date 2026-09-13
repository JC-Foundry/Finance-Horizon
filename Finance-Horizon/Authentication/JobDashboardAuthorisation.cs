using Hangfire.Dashboard;

namespace Finance_Horizon.Authentication;

/// <summary>
/// Who may open the background job dashboard.
/// </summary>
/// <remarks>
/// Hangfire's dashboard sits outside the Razor Pages pipeline, so the application's fallback authorisation
/// policy never reaches it. Left alone it allows local requests only, which silently becomes "anyone" the
/// moment something else terminates TLS in front of it. This is the check that actually holds.
/// <para>
/// The dashboard shows every user's job runs and can trigger and delete them, so it is operational rather
/// than personal: signing in is not enough, and <see cref="AppRoles.ApplicationManager"/> is required.
/// </para>
/// </remarks>
public class JobDashboardAuthorisation : IDashboardAuthorizationFilter
{
    public bool Authorize(DashboardContext context)
    {
        var user = context.GetHttpContext().User;

        return user.Identity?.IsAuthenticated == true
               && user.IsInRole(AppRoles.ApplicationManager);
    }
}
