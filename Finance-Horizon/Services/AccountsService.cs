using FH.Data.Enums;
using FH.Data.Models;
using Finance_Horizon.Helpers;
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
    /// The accounts open for at least part of a month: every open account, and any closed on or after the day
    /// the month began. In the same order as every other account list.
    /// </summary>
    /// <remarks>
    /// Accounts added after the month still appear. The date an account was added here is not when it was
    /// opened, since accounts are often added precisely to fill in the months before.
    /// </remarks>
    public async Task<List<FinanceAccount>> GetFinanceAccountEntitiesOpenDuring(ushort year, ushort month)
        => await QueryAccountsOpenOnOrAfter(new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc))
            .ToListAsync();

    /// <summary>
    /// The accounts open for at least part of a year, on the same rule as the month overload.
    /// </summary>
    /// <remarks>
    /// For a caller that needs every month of a year at once. Narrowing the result to one of those months is
    /// then an in-memory filter on the closure date against that month's first day, rather than twelve more
    /// round trips.
    /// </remarks>
    public async Task<List<FinanceAccount>> GetFinanceAccountEntitiesOpenDuringYear(ushort year)
        => await QueryAccountsOpenOnOrAfter(new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Utc))
            .ToListAsync();

    // Open, or closed no earlier than the period began. Deliberately not FilterDeleted: closed accounts are
    // wanted here, and which of them count is decided by the date rather than by the flag.
    private IQueryable<FinanceAccount> QueryAccountsOpenOnOrAfter(DateTime periodStart)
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