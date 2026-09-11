using FH.Data.Enums;
using FH.Data.Models;
using Finance_Horizon.Models.InputModels;
using Finance_Horizon.Services;
using Finance_Horizon.Services.Snapshots;
using JC.Core.Models;
using JC.Web.UI.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Finance_Horizon.Pages.Settings.Accounts;

public class EditModel : PageModel
{
    private readonly AccountsService _accountsService;
    private readonly SnapshotRecordCache _recordCache;
    private readonly IUserInfo _userInfo;
    public bool Adding { get; private set; }

    public EditModel(AccountsService accountsService,
        SnapshotRecordCache recordCache,
        IUserInfo userInfo)
    {
        _accountsService = accountsService;
        _recordCache = recordCache;
        _userInfo = userInfo;
    }

    [BindProperty]
    public AccountInputModel Input { get; set; } = new();

    public List<SelectListItem> AccountTypes { get; set; } = [];

    // A placeholder rather than defaulting to the first type, since the choice can never be changed.
    public void SetupPage()
        => AccountTypes = DropdownHelper.FromEnum<AccountType>().WithPlaceholder("Choose a type");

    public void SetupAdding(string? id)
        => Adding = string.IsNullOrWhiteSpace(id);

    public async Task<IActionResult> OnGet(string? id)
    {
        SetupAdding(id);
        SetupPage();

        if (Adding)
            return Page();

        var account = await _accountsService.GetFinanceAccountEntity(id!, asNoTracking: true);
        if (account == null) return NotFound();

        Input = new AccountInputModel(account);
        return Page();
    }

    public async Task<IActionResult> OnPost(string? id)
    {
        SetupAdding(id);
        SetupPage();

        FinanceAccount? account = null;
        if (!Adding)
        {
            // Resolved before validation, because the type is never posted when editing and a redraw
            // still has to show it.
            account = await _accountsService.GetFinanceAccountEntity(id!);
            if (account == null) return NotFound();

            Input.AccountType = account.AccountType;
        }

        if (!ModelState.IsValid)
            return Page();

        var wrapper = new ModelStateWrapper(ModelState);
        bool result;
        if (Adding)
        {
            account = new FinanceAccount(_userInfo.UserId);
            Input.FillForNew(account);
            result = await _accountsService.TryCreateAccount(account, wrapper);
        }
        else
        {
            Input.Fill(account!);
            result = await _accountsService.TryUpdateAccount(account!, wrapper);
        }

        if (!result)
            return Page();

        if(Adding)
            _recordCache.Invalidate();
        
        TempData["StatusMessage"] = Adding ? "Account added." : "Account saved.";
        return RedirectToPage("Index");
    }
}
