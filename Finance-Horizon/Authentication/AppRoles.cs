using JC.CAP.Authentication;

namespace Finance_Horizon.Authentication;

/// <summary>
/// The application's role catalogue, published to CAP at startup.
/// </summary>
public class AppRoles : SystemRoles
{
    // Deliberately empty. Every record in Financial Horizon is scoped to the user who
    // owns it, so authorisation needs no role until something has to cross between
    // users — an administrator surface, or shared access to another user's figures.
    //
    // An empty catalogue is a valid publish, and still proves the application can
    // reach CAP as itself. Add roles here as a const pair, {Name} and {Name}Desc:
    //
    //     public const string Administrator = nameof(Administrator);
    //     public const string AdministratorDesc = "Full access to every user's data.";
    //
    // Worth knowing before you do: CAP marks roles it holds that a publish does not
    // name as stale rather than deleting them, so adding a role is much cheaper than
    // removing one later.
}
