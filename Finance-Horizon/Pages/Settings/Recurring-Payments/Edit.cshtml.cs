using FH.Data.Enums;
using FH.Data.Models;
using Finance_Horizon.Models.InputModels;
using Finance_Horizon.Services;
using JC.Core.Models;
using JC.Web.UI.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Finance_Horizon.Pages.Settings.RecurringPayments;

public class EditModel : PageModel
{
    private readonly RecurringPaymentService _recurringPaymentService;
    private readonly AccountsService _accountsService;
    private readonly IUserInfo _userInfo;
    public bool Adding { get; private set; }

    public EditModel(RecurringPaymentService recurringPaymentService,
        AccountsService accountsService,
        IUserInfo userInfo)
    {
        _recurringPaymentService = recurringPaymentService;
        _accountsService = accountsService;
        _userInfo = userInfo;
    }

    [BindProperty] 
    public RecurringPaymentInputModel Input { get; set; } = new();
    
    public List<SelectListItem> Occurrences { get; set; } = [];
    public List<SelectListItem> Accounts { get; set; } = [];

    public async Task SetupPage()
    {
        Occurrences = DropdownHelper.FromEnum<PaymentOccurrence>();
        Accounts = await _accountsService.GetFinanceAccountsDropdown();
    }

    public void SetupAdding(string? id)
        => Adding = string.IsNullOrWhiteSpace(id);
    
    public async Task<IActionResult> OnGet(string? id)
    {
        SetupAdding(id);
        await SetupPage();
        
        if(Adding)
            return Page();

        var rp = await _recurringPaymentService.GetRecurringPaymentEntity(id!);
        if (rp == null) return NotFound();
        
        Input = new RecurringPaymentInputModel(rp);
        return Page();
    }

    public async Task<IActionResult> OnPost(string? id)
    {
        SetupAdding(id);
        await SetupPage();
        
        if(!ModelState.IsValid)
            return Page();

        var wrapper = new ModelStateWrapper(ModelState);
        bool result;
        if (Adding)
        {
            if(Input.Amount == null)
            {
                wrapper.AddModelError(nameof(Input.Amount), "Amount is required.");
                return Page();
            }
            
            var rp = new RecurringPayment(_userInfo.UserId);
            Input.Fill(rp);
            result = await _recurringPaymentService.TryCreateRecurringPayment(rp, (decimal)Input.Amount, wrapper);
        }
        else
        {
            var rp = await _recurringPaymentService.GetRecurringPaymentEntity(id!);
            if(rp == null) return NotFound();
            
            Input.Fill(rp);
            result = await _recurringPaymentService.TryUpdateRecurringPayment(rp, wrapper);
        }
        
        return result ? RedirectToPage("Index") : Page();
    }
}
