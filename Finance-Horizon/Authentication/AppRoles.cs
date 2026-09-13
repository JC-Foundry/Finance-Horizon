using JC.CAP.Authentication;

namespace Finance_Horizon.Authentication;

/// <summary>
/// The application's role catalogue, published to CAP at startup.
/// </summary>
public class AppRoles : SystemRoles
{
    // Every record in Financial Horizon is scoped to the user who owns it, so nothing
    // about the application itself needs a role. This one is not about data at all:
    // it guards the background job dashboard, which is operational rather than personal,
    // and shows every user's job runs to whoever can open it.
    //
    // Worth knowing: CAP marks roles it holds that a publish does not name as stale
    // rather than deleting them, so adding a role is much cheaper than removing one.
    public const string ApplicationManager = nameof(ApplicationManager);
    public const string ApplicationManagerDesc = "Can view and manage the application's background jobs.";
}
