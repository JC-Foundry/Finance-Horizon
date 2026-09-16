using FH.Data.Enums;
using FH.Data.Helpers;
using FH.Data.Models;
using Finance_Horizon.Helpers;
using Finance_Horizon.Models;
using Finance_Horizon.Models.ViewModels;
using Finance_Horizon.Services.Snapshots;
using JC.Core.Enums;
using JC.Core.Extensions;
using JC.Core.Models;
using JC.Core.Models.Pagination;
using JC.Core.Services.DataRepositories;
using JC.Web.UI.Helpers;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Finance_Horizon.Services;

public class AccountsService
{
    private readonly IRepositoryManager _repos;
    private readonly ILogger<AccountsService> _logger;
    private readonly IUserInfo _userInfo;

    public AccountsService(IRepositoryManager repos,
        ILogger<AccountsService> logger,
        IUserInfo userInfo)
    {
        _repos = repos;
        _logger = logger;
        _userInfo = userInfo;
    }

    #region Queries
    
    private IQueryable<FinanceAccount> QueryAccounts(string? search, bool asNoTracking, AccountType? type)
    {
        var query = _repos.GetRepository<FinanceAccount>()
            .AsQueryable().FilterDeleted(DeletedQueryType.OnlyActive);

        if (asNoTracking)
            query = query.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim().ToLower();
            query = query.Where(a => a.Name.ToLower().Contains(search)
                                     || (!string.IsNullOrEmpty(a.Description) && a.Description.ToLower().Contains(search)));
        }
        
        if(type.HasValue)
            query = query.Where(a => a.AccountType == type.Value);
        
        return query.OrderBy(a => a.AccountType)
            .ThenBy(a => a.Name);
    }

    public async Task<List<SelectListItem>> GetFinanceAccountsDropdown(string? selectedAccountId = null)
    {
        var accounts = await QueryAccounts(null, true, null)
            .ToListAsync();
        return DropdownHelper.FromCollection(accounts, 
            a => a.Name, 
            a => a.Id, 
            a => a.Id == selectedAccountId);
    }
    
    public async Task<IPagination<AccountViewModel>> GetFinanceAccounts(int pageNumber, int pageSize,
        string? search = null, AccountType? type = null)
    {
        var list = await QueryAccounts(search, true, type)
            .ToPagedListAsync(pageNumber, pageSize);
        return new PagedList<AccountViewModel>(
            list.Select(a => new AccountViewModel(a)), 
            pageNumber, 
            pageSize, 
            list.TotalCount);
    }

    public async Task<AccountViewModel?> GetFinanceAccount(string accountId)
    {
        var account = await GetFinanceAccountEntity(accountId, true);
        return account == null ? null : new AccountViewModel(account);
    }
    
    public async Task<List<FinanceAccount>> GetFinanceAccountEntities()
        => await QueryAccounts(null, false, null)
            .ToListAsync();
    
    public async Task<FinanceAccount?> GetFinanceAccountEntity(string accountId, bool asNoTracking = false)
        => await QueryAccounts(null, asNoTracking, null)
            .FirstOrDefaultAsync(a => a.Id == accountId);

    /// <summary>
    /// Whether a month is one this account should still be asked about.
    /// </summary>
    /// <remarks>
    /// Closing an account answers the month the application is currently asking for, not the calendar month
    /// the closure falls in. With a snapshot day of the 31st, closing on 12 September happens while August is
    /// still being asked for, so the account is closed for August and only the months before it still belong
    /// to the account.
    /// <para>
    /// The window is worked out from the settings as they stand, since nothing records what they were at the
    /// time. Changing the snapshot day therefore moves it for every account already closed, which shows up as
    /// a month changing between complete and part recorded with no snapshot having been touched.
    /// </para>
    /// <para>
    /// <b>Opening is measured by the calendar month instead, and deliberately not by the window.</b> Closing is
    /// an instruction about what the application should ask for next, so the window it was asking for is the
    /// right frame. A date opened is a fact about the world: an account opened in August has no position in
    /// July whatever window happened to be open that day. Without a date opened nothing is assumed, and every
    /// month back to <see cref="DateHelper.MinYear"/> is asked about, as it always was.
    /// </para>
    /// <para>
    /// Only what is asked about, never what is kept. A snapshot already recorded for a month before the account
    /// opened stays, and stays visible; it simply stops being chased.
    /// </para>
    /// </remarks>
    public static bool IsAskedAbout(FinanceAccount account, ushort year, ushort month, SnapshotSettings settings)
    {
        var period = new DateTime(year, month, 1);

        if (account.DateOpened is { } opened && period < new DateTime(opened.Year, opened.Month, 1))
            return false;

        return !account.IsDeleted
               || (account.DeletedUtc is { } closedUtc
                   && period < DateHelper.GetSnapshotPeriod(settings, closedUtc.ToLocalTime()));
    }

    /// <summary>
    /// The accounts a month should ask about, in the same order as every other account list.
    /// </summary>
    /// <remarks>
    /// Accounts added after the month still appear, unless they carry a date opened. When an account was added
    /// is not when it was opened, since accounts are often added precisely to fill in the months before, which
    /// is what the date opened is there to tell apart.
    /// <para>
    /// The query narrows to a rough superset and <see cref="IsAskedAbout"/> settles it, because the real rule
    /// turns on a snapshot window worked out per account and does not translate to SQL.
    /// </para>
    /// </remarks>
    public async Task<List<FinanceAccount>> GetFinanceAccountEntitiesOpenDuring(ushort year, ushort month,
        SnapshotSettings settings)
        => (await QueryAccountsClosedOnOrAfter(new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc))
                .ToListAsync())
            .Where(a => IsAskedAbout(a, year, month, settings))
            .ToList();

    /// <summary>
    /// Every account any month of a year might ask about, for a caller working through all twelve.
    /// </summary>
    /// <remarks>
    /// A superset, narrowed per month by <see cref="IsAskedAbout"/> rather than by twelve more round trips.
    /// Safe as one: a month of the year can only belong to an account closed on or after February of it, so
    /// starting at January cannot miss one.
    /// </remarks>
    public async Task<List<FinanceAccount>> GetFinanceAccountEntitiesOpenDuringYear(ushort year)
        => await QueryAccountsClosedOnOrAfter(new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Utc))
            .ToListAsync();

    /// <summary>
    /// Every account, closed ones included, in the same order as every other account list.
    /// </summary>
    /// <remarks>For reporting, where what a closed account means is decided by each report.</remarks>
    public async Task<List<FinanceAccount>> GetFinanceAccountEntitiesIncludingClosed()
        => await _repos.GetRepository<FinanceAccount>()
            .AsQueryable().AsNoTracking()
            .OrderBy(a => a.AccountType)
            .ThenBy(a => a.Name)
            .ToListAsync();

    // Open, or closed no earlier than the period began. Deliberately not FilterDeleted: closed accounts are
    // wanted here, and which of them count is decided by the date rather than by the flag.
    private IQueryable<FinanceAccount> QueryAccountsClosedOnOrAfter(DateTime periodStart)
        => _repos.GetRepository<FinanceAccount>()
            .AsQueryable().AsNoTracking()
            .Where(a => !a.IsDeleted || a.DeletedUtc >= periodStart)
            .OrderBy(a => a.AccountType)
            .ThenBy(a => a.Name);

    #endregion



    #region CRUD

    private void ValidateAccount(FinanceAccount account, ModelStateWrapper modelState)
    {
        account.ValidateOwnership(_userInfo);
        
        if(string.IsNullOrWhiteSpace(account.Name))
            modelState.AddModelError(nameof(account.Name), "Account name is required.");
        
        if(account.Name?.Length > 100)
            modelState.AddModelError(nameof(account.Name), "Account name cannot exceed 100 characters.");
        
        if(!string.IsNullOrEmpty(account.Description) && account.Description.Length > 10240)
            modelState.AddModelError(nameof(account.Description), "Account description cannot exceed 10240 characters.");
        
        if(!Enum.IsDefined(account.AccountType))
            modelState.AddModelError(nameof(account.AccountType), "Account type is required.");

        ValidateDateOpened(account, modelState);
    }

    /// <summary>
    /// A date opened has to be a day that has happened, and cannot come after the account was closed.
    /// </summary>
    /// <remarks>
    /// A date before <see cref="DateHelper.MinYear"/> is left alone rather than refused: it asks about every
    /// month the application holds, which is what leaving it blank already does.
    /// </remarks>
    private static void ValidateDateOpened(FinanceAccount account, ModelStateWrapper modelState)
    {
        if (account.DateOpened is not { } opened)
            return;

        //Local, as the snapshot window is: a day is a day where the person is
        if (opened.Date > DateTime.Today)
            modelState.AddModelError(nameof(account.DateOpened), "The date opened cannot be in the future.");

        if (account.DeletedUtc is { } closed && opened.Date > closed.ToLocalTime().Date)
            modelState.AddModelError(nameof(account.DateOpened),
                "The date opened cannot be after the account was closed.");
    }

    public async Task<bool> TryCreateAccount(FinanceAccount account, ModelStateWrapper modelState)
    {
        ValidateAccount(account, modelState);
        if(!modelState.IsValid)
            return false;
        
        await _repos.GetRepository<FinanceAccount>()
            .AddAsync(account);
        return true;
    }
    
    public async Task<bool> TryUpdateAccount(FinanceAccount account, ModelStateWrapper modelState)
    {
        ValidateAccount(account, modelState);
        if(!modelState.IsValid)
            return false;
        
        await _repos.GetRepository<FinanceAccount>()
            .UpdateAsync(account);
        return true;
    }

    public async Task<bool> TryDeleteAccount(string accountId)
    {
        var account = await GetFinanceAccountEntity(accountId);
        return account != null && await TryDeleteAccount(account);
    }
    
    public async Task<bool> TryDeleteAccount(FinanceAccount account)
    {
        account.ValidateOwnership(_userInfo);

        //Fetch all recurring payments linked to this account, even soft deleted ones
        //This is so all their references can be set to NULL
        var recurringPaymentsToNull = await _repos.GetRepository<RecurringPayment>()
            .AsQueryable().Where(rp => rp.AccountId == account.Id)
            .ToListAsync();
        foreach (var rp in recurringPaymentsToNull)
        {
            rp.AccountId = null;
        }

        //Note: snapshots (account and credit) do not get soft deleted.
        //Decision was made to keep snapshots visible and live, even when an account has been deleted.
        //Deleting an account is classed as "closing an account" and it cannot be reversed (without manual SQL/DB access)

        await _repos.BeginTransactionAsync();
        try
        {
            if(recurringPaymentsToNull.Count != 0)
                await _repos.GetRepository<RecurringPayment>()
                    .UpdateRangeAsync(recurringPaymentsToNull, saveNow: false);
            
            await _repos.GetRepository<FinanceAccount>()
                .SoftDeleteAsync(account, saveNow: false);
            
            await _repos.CommitTransactionAsync();
            return true;
        }
        catch (Exception ex)
        {
            await _repos.RollbackTransactionAsync();
            _logger.LogError(ex, "Unable to delete account {Id} with {RecurringPaymentsCount} linked recurring payments.",
                account.Id, recurringPaymentsToNull.Count);
            return false;
        }
    }

    #endregion
}
