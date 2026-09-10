using FH.Data.Enums;
using FH.Data.Models;
using FH.Data.Models.Snapshots;
using Finance_Horizon.Helpers;
using Finance_Horizon.Models.ViewModels;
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
    
    public async Task<FinanceAccount?> GetFinanceAccountEntity(string accountId, bool asNoTracking = false)
        => await QueryAccounts(null, asNoTracking, null)
            .FirstOrDefaultAsync(a => a.Id == accountId);
    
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

        //Get all account snapshots that are NOT soft deleted and linked to this account
        //This is so all of them can be soft deleted. Not set to NULL because it is a required FK
        var accountSnapshotsToDelete = await _repos.GetRepository<AccountSnapshot>()
            .AsQueryable().FilterDeleted(DeletedQueryType.OnlyActive)
            .Where(s => s.AccountId == account.Id)
            .ToListAsync();
        
        //Get all credit snapshots that are NOT soft deleted and linked to this account
        //This is so all of them can be soft deleted. Not set to NULL because it is a required FK
        var creditSnapshotsToDelete = await _repos.GetRepository<CreditSnapshot>()
            .AsQueryable().FilterDeleted(DeletedQueryType.OnlyActive)
            .Where(cs => cs.AccountId == account.Id)
            .ToListAsync();

        await _repos.BeginTransactionAsync();
        try
        {
            if(recurringPaymentsToNull.Count != 0)
                await _repos.GetRepository<RecurringPayment>()
                    .UpdateRangeAsync(recurringPaymentsToNull, saveNow: false);
            
            if(accountSnapshotsToDelete.Count != 0)
                await _repos.GetRepository<AccountSnapshot>()
                    .SoftDeleteRangeAsync(accountSnapshotsToDelete, saveNow: false);
            
            if(creditSnapshotsToDelete.Count != 0)
                await _repos.GetRepository<CreditSnapshot>()
                    .SoftDeleteRangeAsync(creditSnapshotsToDelete, saveNow: false);
            
            await _repos.GetRepository<FinanceAccount>()
                .SoftDeleteAsync(account, saveNow: false);
            
            await _repos.CommitTransactionAsync();
            return true;
        }
        catch (Exception ex)
        {
            await _repos.RollbackTransactionAsync();
            _logger.LogError(ex, "Unable to delete account {Id} with {RecurringPaymentsCount} linked recurring payments, " +
                                 "{AccountCount} account snapshots, and {CreditCount} credit snapshots.", 
                account.Id, recurringPaymentsToNull.Count, accountSnapshotsToDelete.Count, creditSnapshotsToDelete.Count);
            return false;
        }
    }

    #endregion
}