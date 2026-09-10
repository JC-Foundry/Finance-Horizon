using FH.Data.Models;
using Finance_Horizon.Models.InputModels;
using Finance_Horizon.Models.ViewModels;
using Finance_Horizon.Services;
using JC.Web.UI.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Finance_Horizon.Pages.Settings.RecurringPayments.Rates;

/// <summary>
/// Records a price change: a new rate that runs from a date onwards, ending the one before it.
/// </summary>
public class NewModel : PageModel
{
    private readonly RecurringPaymentService _recurringPaymentService;

    public NewModel(RecurringPaymentService recurringPaymentService)
    {
        _recurringPaymentService = recurringPaymentService;
    }

    [BindProperty]
    public RecurringPaymentRateInputModel Input { get; set; } = new();

    /// <summary>The payment the rate belongs to, for the heading and the current price.</summary>
    public RecurringPaymentViewModel? Payment { get; private set; }

    public async Task<IActionResult> OnGet(string recurringPaymentId)
        => await SetupPage(recurringPaymentId) ? Page() : NotFound();

    public async Task<IActionResult> OnPost(string recurringPaymentId)
    {
        if (!await SetupPage(recurringPaymentId))
            return NotFound();

        if (!ModelState.IsValid)
            return Page();

        var wrapper = new ModelStateWrapper(ModelState);

        // Only required when the rate is not starting today, so it cannot be an attribute.
        if (!Input.StartToday && Input.EffectiveFrom is null)
        {
            wrapper.AddModelError(nameof(Input.EffectiveFrom),
                "A start date is required when the rate does not start today.");
            return Page();
        }

        var rate = new RecurringPaymentRate();
        Input.FillForNew(rate);

        var result = Input.StartToday
            ? await _recurringPaymentService.TryCreateAndStartNewRate(recurringPaymentId, rate, wrapper)
            : await _recurringPaymentService.TryCreateNewRate(recurringPaymentId, rate, wrapper);

        if (!result)
            return Page();

        TempData["StatusMessage"] = "New rate saved.";
        return RedirectToPage("../Index");
    }

    // The query is ownership scoped, so nothing found means either gone or not theirs.
    private async Task<bool> SetupPage(string recurringPaymentId)
    {
        Payment = await _recurringPaymentService.GetRecurringPayment(recurringPaymentId);
        return Payment is not null;
    }
}
