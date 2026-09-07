using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Finance_Horizon.Pages;

/// <summary>
/// The signed-in account home. Deliberately carries no authorisation attribute: the application-wide
/// fallback policy in Program.cs already requires an authenticated user for anything that does not
/// opt out with [AllowAnonymous].
/// </summary>
public class DashboardModel : PageModel
{
    public void OnGet()
    {
    }
}
