using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Finance_Horizon.Pages;

/// <summary>
/// The public landing page, which is also the about page, and the escape hatch from the
/// application-wide fallback policy.
/// </summary>
/// <remarks>
/// The account URLs come from <see cref="Services.AccountLinkService"/>, injected into the view
/// directly rather than forwarded through here, so the page and the navigation bar render the same
/// links from the same place.
/// </remarks>
[AllowAnonymous]
public class IndexModel : PageModel
{
    public void OnGet()
    {
    }
}
