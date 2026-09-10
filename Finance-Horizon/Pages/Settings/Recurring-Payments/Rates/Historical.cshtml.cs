using FH.Data.Models;
using Finance_Horizon.Models.InputModels;
using Finance_Horizon.Models.ViewModels;
using Finance_Horizon.Services;
using JC.Web.UI.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Finance_Horizon.Pages.Settings.RecurringPayments.Rates;

/// <summary>
/// Records what a payment cost over a period in the past that has no rate against it.
/// </summary>
/// <remarks>
/// The counterpart to <see cref="NewModel"/>. That one changes the price from a date onwards and
/// ends whatever ran before it; this one only fills a gap and never moves an existing rate.
/// </remarks>
public class HistoricalModel : PageModel
{
    private readonly RecurringPaymentService _recurringPaymentService;

    public HistoricalModel(RecurringPaymentService recurringPaymentService)
    {
        _recurringPaymentService = recurringPaymentService;
    }

    [BindProperty]
    public RecurringPaymentRateInputModel Input { get; set; } = new();

    /// <summary>The payment the rate belongs to, with every rate already recorded against it.</summary>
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

        // A past rate is a closed period, so both ends are required. Checked here rather than as
        // attributes because the same input model serves the new-rate page, where the start date is
        // optional and the end date is never set at all.
        if (Input.EffectiveFrom is null)
            wrapper.AddModelError(nameof(Input.EffectiveFrom), "A start date is required.");

        if (Input.EffectiveTo is null)
            wrapper.AddModelError(nameof(Input.EffectiveTo), "An end date is required.");

        if (!wrapper.IsValid)
            return Page();

        var rate = new RecurringPaymentRate();
        Input.FillForHistorical(rate);

        if (!await _recurringPaymentService.TryCreateHistoricalRate(recurringPaymentId, rate, wrapper))
            return Page();

        TempData["StatusMessage"] = "Past rate saved.";
        return RedirectToPage("../Index");
    }

    // Every rate, not just the active one, so the page can show what is already covered and the
    // gaps are visible without leaving the form.
    private async Task<bool> SetupPage(string recurringPaymentId)
    {
        Payment = await _recurringPaymentService.GetRecurringPayment(recurringPaymentId, includeHistory: true);
        return Payment is not null;
    }
}
