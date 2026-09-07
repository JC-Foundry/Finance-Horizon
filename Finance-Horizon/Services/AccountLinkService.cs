using JC.CAP.Authentication;
using JC.CAP.Models.Options;
using JC.CAP.Services;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

namespace Finance_Horizon.Services;

/// <summary>
/// The sign-in, registration, sign-out and account-management URLs, built once for every surface
/// that needs them. The navigation bar and the landing page both render them, and they have to agree
/// on where a visitor lands afterwards.
/// </summary>
public class AccountLinkService(
    CapLinks links,
    IOptions<CapOptions> capOptions,
    LinkGenerator linkGenerator,
    IHttpContextAccessor httpContextAccessor)
{
    private const string DashboardPage = "/Dashboard";
    private const string LandingPage = "/Index";

    private HttpContext Context => httpContextAccessor.HttpContext
        ?? throw new InvalidOperationException(
            $"{nameof(AccountLinkService)} builds URLs from the current request and cannot be used outside one.");

    /// <summary>Where a signed-in visitor is sent.</summary>
    public string Dashboard => linkGenerator.GetPathByPage(Context, DashboardPage) ?? DashboardPage;

    /// <summary>The account's own profile, password, two-factor and personal data.</summary>
    public string Manage => links.Manage;

    /// <summary>
    /// Self-registration, returning to the dashboard once the account is confirmed. Absolute because
    /// the journey can be finished later from a confirmation email, possibly on another device.
    /// </summary>
    public string Register => links.RegisterReturningTo(linkGenerator.GetUriByPage(Context, DashboardPage));

    /// <summary>Signs in, then returns to the dashboard.</summary>
    public string SignIn => WithReturnUrl(capOptions.Value.SignInPath, Dashboard);

    /// <summary>
    /// Ends the session and returns to the landing page. POST only, and the endpoint validates an
    /// antiforgery token, so this belongs on a form rather than a link.
    /// </summary>
    public string SignOut => WithReturnUrl(
        capOptions.Value.SignOutPath,
        linkGenerator.GetPathByPage(Context, LandingPage) ?? "/");

    // The configured paths are read rather than the default constants, since what was configured is
    // what was actually mapped.
    private static string WithReturnUrl(string path, string returnUrl)
        => QueryHelpers.AddQueryString(path, CapEndpoints.ReturnUrlParameter, returnUrl);
}
