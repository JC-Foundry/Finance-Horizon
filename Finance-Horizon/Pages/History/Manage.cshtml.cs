using FH.Data.Helpers;
using Finance_Horizon.Models;
using Finance_Horizon.Models.Import;
using Finance_Horizon.Services.Snapshots;
using Finance_Horizon.Services.Snapshots.Import;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Finance_Horizon.Pages.History;

/// <summary>
/// Erasing what was recorded, by month, by year, or all of it, for one account or for every account.
/// </summary>
/// <remarks>
/// Everything here is permanent. Snapshots cannot be soft deleted, because a deleted row would keep hold of
/// the month and account it was recorded against and block that month ever being recorded again, so this
/// removes them outright.
/// <para>
/// Correcting a single figure belongs in the ledger rather than here. This page is for a user who wants a
/// month, a year or an account gone.
/// </para>
/// <para>
/// A copy of what is recorded can be downloaded first, in the layout Import History takes, so erasing need not
/// be the end of it.
/// </para>
/// </remarks>
public class ManageModel : PageModel
{
    /// <summary>What a user types before everything can be erased at once.</summary>
    public const string ErasePhrase = "ERASE";

    private readonly SnapshotLedgerService _ledger;
    private readonly SnapshotExportService _export;

    public ManageModel(SnapshotLedgerService ledger,
        SnapshotExportService export)
    {
        _ledger = ledger;
        _export = export;
    }

    public SnapshotInventory Inventory { get; private set; } = SnapshotInventory.Empty;

    /// <summary>The account everything on the page is narrowed to, or null for every account.</summary>
    public string? AccountId { get; private set; }

    /// <summary>The narrowed account itself, for wording that names it.</summary>
    public SnapshotAccountInventory? SelectedAccount
        => AccountId is null ? null : Inventory.Accounts.FirstOrDefault(a => a.AccountId == AccountId);

    /// <summary>How the scope reads in a sentence: the account's name, or everything.</summary>
    public string ScopeDescription
        => SelectedAccount is { } account ? account.AccountName : "all of your accounts";

    [TempData]
    public string? StatusMessage { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync(string? accountId)
        => await LoadAsync(accountId);

    public async Task<IActionResult> OnPostClearMonthAsync(ushort year, ushort month, string? accountId)
    {
        var forAccount = await DescribeAccountAsync(accountId);
        return Cleared(await _ledger.TryClearSnapshotMonth(year, month, accountId),
            $"{DateHelper.GetMonthDisplay(month)} {year}", forAccount, accountId);
    }

    public async Task<IActionResult> OnPostClearYearAsync(ushort year, string? accountId)
    {
        var forAccount = await DescribeAccountAsync(accountId);
        return Cleared(await _ledger.TryClearSnapshotYear(year, accountId),
            year.ToString(), forAccount, accountId);
    }

    public async Task<IActionResult> OnPostClearAllAsync(string? accountId)
    {
        var forAccount = await DescribeAccountAsync(accountId);
        return Cleared(await _ledger.TryClearAllSnapshots(accountId), "everything", forAccount, accountId);
    }

    /// <summary>
    /// Downloads a copy of everything recorded, for the account chosen or for every account.
    /// </summary>
    /// <remarks>
    /// A download leaves the page where it was, so only an empty copy comes back to the page, to say there was
    /// nothing to copy rather than handing over a file with nothing in it.
    /// </remarks>
    public async Task<IActionResult> OnPostExportAsync(string? accountId)
    {
        var export = await _export.GetExport(accountId);

        if (export.IsEmpty)
        {
            StatusMessage = $"There is nothing recorded{await DescribeAccountAsync(accountId)} to download.";
            return RedirectToPage(new { accountId });
        }

        var name = $"financial-horizon-history-copy-{DateTime.Now:yyyy-MM-dd}.csv";

        return File(SnapshotImportCsv.ToDownload(export.Csv), SnapshotImportCsv.ContentType, name);
    }

    /// <summary>
    /// Turns the result of a clearance into something to say, then starts the page again.
    /// </summary>
    /// <remarks>
    /// Null means it failed. A count of none is a success with nothing to show for it, and is worth saying
    /// plainly rather than reporting as though something happened.
    /// </remarks>
    private IActionResult Cleared(int? cleared, string scope, string forAccount, string? accountId)
    {
        if (cleared is null)
            ErrorMessage = $"{scope} could not be erased{forAccount}. Nothing was changed.";
        else if (cleared == 0)
            StatusMessage = $"There was nothing recorded for {scope}{forAccount}.";
        else
            StatusMessage = cleared == 1
                ? $"Erased 1 snapshot from {scope}{forAccount}."
                : $"Erased {cleared} snapshots from {scope}{forAccount}.";

        return RedirectToPage(new { accountId });
    }

    // Read before the clearance rather than after it. Erasing an account's last snapshot takes the account
    // out of the inventory, and the message would then be unable to name what it had just erased.
    private async Task<string> DescribeAccountAsync(string? accountId)
    {
        if (string.IsNullOrWhiteSpace(accountId))
            return string.Empty;

        var inventory = await _ledger.GetSnapshotInventory();
        var account = inventory.Accounts.FirstOrDefault(a => a.AccountId == accountId);

        return account is null ? string.Empty : $" for {account.AccountName}";
    }

    private async Task LoadAsync(string? accountId)
    {
        // Blank means every account, which is what the chooser posts for its first option
        AccountId = string.IsNullOrWhiteSpace(accountId) ? null : accountId;
        Inventory = await _ledger.GetSnapshotInventory(AccountId);
    }
}
