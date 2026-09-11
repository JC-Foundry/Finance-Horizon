using Finance_Horizon.Models;
using Finance_Horizon.Models.ViewModels;
using Finance_Horizon.Services;
using JC.Core.Models.Pagination;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Finance_Horizon.Pages.Settings.RecurringPayments;

/// <summary>
/// The recurring payments a user is tracking, with the rate each one currently charges. Every
/// payment's full rate history is one click away in its own modal.
/// </summary>
/// <remarks>
/// Two queries serve the whole page: one for the payments, one for their rates. Asking for the
/// non-active rates as well is what lets a row's modal show the full history without a second trip,
/// which is why the table picks the current rate out of the loaded set rather than querying for it.
/// </remarks>
public class IndexModel : PageModel
{
    private readonly RecurringPaymentService _payments;

    public IndexModel(RecurringPaymentService payments)
    {
        _payments = payments;
    }

    public IPagination<RecurringPaymentViewModel> Payments { get; private set; } =
        new PagedList<RecurringPaymentViewModel>([], 1, AppDictionary.RecurringPaymentsPageSize, 0);

    /// <summary>The page being viewed, carried through a delete so it returns where it came from.</summary>
    /// <remarks>
    /// Named pageNumber rather than page: Razor Pages already owns "page" as a route value, and a
    /// query string using it collides with the routing rather than binding here.
    /// </remarks>
    public int PageNumber { get; private set; } = 1;

    [TempData]
    public string? StatusMessage { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync(int pageNumber = 1)
    {
        // A page beyond the end clamps to the last one rather than showing an empty table, so only
        // a number below the first has to be corrected here.
        PageNumber = pageNumber < 1 ? 1 : pageNumber;

        Payments = await _payments.GetRecurringPayments(
            PageNumber, AppDictionary.RecurringPaymentsPageSize, includeHistory: true);
    }

    public async Task<IActionResult> OnPostDeleteAsync(string id, int pageNumber = 1)
    {
        if (await _payments.TryDeleteRecurringPayment(id))
            StatusMessage = "Recurring payment deleted.";
        else
            ErrorMessage = "That recurring payment could not be deleted.";

        return RedirectToPage(new { pageNumber });
    }

    public async Task<IActionResult> OnPostDeleteRateAsync(string recurringPaymentId, string rateId, int pageNumber = 1)
    {
        if (await _payments.TryDeleteHistoricalRate(recurringPaymentId, rateId))
            StatusMessage = "Rate deleted.";
        else
            ErrorMessage = "That rate could not be deleted. Only rates that have already ended can be removed.";

        return RedirectToPage(new { pageNumber });
    }

    public async Task<IActionResult> OnPostDeleteFutureRateAsync(string recurringPaymentId, string rateId, int pageNumber = 1)
    {
        if (await _payments.TryDeleteFutureRate(recurringPaymentId, rateId))
            StatusMessage = "Scheduled rate deleted.";
        else
            ErrorMessage = "That scheduled rate could not be deleted. It may have already started.";

        return RedirectToPage(new { pageNumber });
    }
}
