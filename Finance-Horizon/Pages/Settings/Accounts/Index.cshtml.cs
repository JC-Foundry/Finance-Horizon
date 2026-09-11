using Finance_Horizon.Models;
using Finance_Horizon.Models.ViewModels;
using Finance_Horizon.Services;
using Finance_Horizon.Services.Snapshots;
using JC.Core.Models.Pagination;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Finance_Horizon.Pages.Settings.Accounts;

/// <summary>
/// The accounts a user is tracking. Closed accounts are not listed: closing cannot be undone, so there
/// is nothing left to do with one here, while its snapshots stay part of the history.
/// </summary>
public class IndexModel : PageModel
{
    private readonly AccountsService _accounts;
    private readonly SnapshotRecordCache _recordCache;

    public IndexModel(AccountsService accounts,
        SnapshotRecordCache recordCache)
    {
        _accounts = accounts;
        _recordCache = recordCache;
    }

    public IPagination<AccountViewModel> Accounts { get; private set; } =
        new PagedList<AccountViewModel>([], 1, AppDictionary.AccountsPageSize, 0);

    /// <summary>The page being viewed, carried through a close so it returns where it came from.</summary>
    /// <remarks>Named pageNumber rather than page, which Razor Pages already owns as a route value.</remarks>
    public int PageNumber { get; private set; } = 1;

    [TempData]
    public string? StatusMessage { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync(int pageNumber = 1)
    {
        // A page beyond the end clamps to the last one, so only a number below the first needs correcting.
        PageNumber = pageNumber < 1 ? 1 : pageNumber;

        Accounts = await _accounts.GetFinanceAccounts(PageNumber, AppDictionary.AccountsPageSize);
    }

    public async Task<IActionResult> OnPostCloseAsync(string id, int pageNumber = 1)
    {
        if (await _accounts.TryDeleteAccount(id))
        {
            StatusMessage = "Account closed.";
            _recordCache.Invalidate();
        }
        else
            ErrorMessage = "That account could not be closed.";

        return RedirectToPage(new { pageNumber });
    }
}
