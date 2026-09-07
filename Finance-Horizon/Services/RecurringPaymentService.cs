using FH.Data.Models;
using FH.Data.Models.ViewModels;
using Finance_Horizon.Helpers;
using JC.Core.Enums;
using JC.Core.Extensions;
using JC.Core.Models;
using JC.Core.Models.Pagination;
using JC.Core.Services.DataRepositories;
using JC.Web.UI.Helpers;
using Microsoft.EntityFrameworkCore;

namespace Finance_Horizon.Services;

public class RecurringPaymentService
{
    private readonly IRepositoryManager _repos;
    private readonly ILogger<RecurringPaymentService> _logger;
    private readonly IUserInfo _userInfo;

    public RecurringPaymentService(IRepositoryManager repos,
        ILogger<RecurringPaymentService> logger,
        IUserInfo userInfo)
    {
        _repos = repos;
        _logger = logger;
        _userInfo = userInfo;
    }

    #region Queries

    private IQueryable<RecurringPayment> QueryRecurringPayments(string? search, bool asNoTracking)
    {
        var query = _repos.GetRepository<RecurringPayment>()
            .AsQueryable().Include(r => r.Account)
            .FilterDeleted(DeletedQueryType.OnlyActive);

        if (asNoTracking)
            query = query.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim().ToLower();
            query = query.Where(r => r.Name.ToLower().Contains(search)
                                     || (!string.IsNullOrEmpty(r.Description) && r.Description.ToLower().Contains(search)));
        }
        
        return query.OrderBy(r => r.Name);
    }

    private IQueryable<RecurringPaymentRate> QueryRecurringPaymentRates(bool asNoTracking, 
        bool includeHistory, params string[] recurringPaymentIds)
    {
        var query = _repos.GetRepository<RecurringPaymentRate>()
            .AsQueryable().FilterDeleted(DeletedQueryType.OnlyActive)
            .Where(r => recurringPaymentIds.Contains(r.RecurringPaymentId));
        
        if(!includeHistory)
            query = query.Where(r => r.EffectiveTo == null);
        
        if (asNoTracking)
            query = query.AsNoTracking();
        
        return query.OrderBy(r => r.EffectiveFrom);
    }

    public async Task<IPagination<RecurringPaymentViewModel>> GetRecurringPayments(int pageNumber, int pageSize, 
        string? search = null, bool includeHistory = false)
    {
        var recurringPayments = await QueryRecurringPayments(search, true)
            .ToPagedListAsync(pageNumber, pageSize);

        var rpIds = recurringPayments.Select(rp => rp.Id).ToArray();
        var rates = 
            await QueryRecurringPaymentRates(true, includeHistory, rpIds)
            .ToListAsync();
        
        return new PagedList<RecurringPaymentViewModel>(
            recurringPayments.Select(rp =>
            {
                var rpRates = rates.Where(r => r.RecurringPaymentId == rp.Id);
                return new RecurringPaymentViewModel(rp, rpRates);
            }), pageNumber, pageSize, recurringPayments.TotalCount);
    }

    public async Task<RecurringPaymentViewModel?> GetRecurringPayment(string recurringPaymentId, bool includeHistory = false)
    {
        var recurringPayment = await QueryRecurringPayments(null, true)
            .FirstOrDefaultAsync(rp => rp.Id == recurringPaymentId);
        if (recurringPayment == null)
            return null;
        
        var rpRates = 
            await QueryRecurringPaymentRates(true, includeHistory, recurringPayment.Id)
            .ToListAsync();
        return new RecurringPaymentViewModel(recurringPayment, rpRates);
    }

    #endregion



    #region CRUD

    private async Task ValidateRecurringPayment(RecurringPayment recurringPayment, ModelStateWrapper modelState)
    {
        //Check entity is owned by current user
        recurringPayment.ValidateOwnership(_userInfo);
        
        if(string.IsNullOrWhiteSpace(recurringPayment.Name))
            modelState.AddModelError(nameof(recurringPayment.Name), "A name for this recurring payment is required.");
        
        if(recurringPayment.Name?.Length > RecurringPayment.NameMaxLength)
            modelState.AddModelError(nameof(recurringPayment.Name), 
                $"The name for this recurring payment cannot be longer than {RecurringPayment.NameMaxLength} characters.");
        
        if(!string.IsNullOrEmpty(recurringPayment.Description) && recurringPayment.Description.Length > RecurringPayment.DescriptionMaxLength)
            modelState.AddModelError(nameof(recurringPayment.Description), 
                $"The description for this recurring payment cannot be longer than {RecurringPayment.DescriptionMaxLength} characters.");

        if (!string.IsNullOrEmpty(recurringPayment.AccountId))
        {
            var validAccount = await _repos.GetRepository<FinanceAccount>()
                .AsQueryable().FilterDeleted(DeletedQueryType.OnlyActive)
                .AnyAsync(a => a.Id == recurringPayment.AccountId);
            if(!validAccount)
                modelState.AddModelError(nameof(recurringPayment.AccountId), "The selected account is invalid.");
        }
    }

    public async Task<bool> TryCreateRecurringPayment(RecurringPayment recurringPayment, decimal rateAmount, ModelStateWrapper modelState)
    {
        await ValidateRecurringPayment(recurringPayment, modelState);
        if(!modelState.IsValid)
            return false;

        var rpRate = new RecurringPaymentRate(recurringPayment)
        {
            Amount = rateAmount
        };
        //Start the rate immediately
        rpRate.StartRate();

        await _repos.BeginTransactionAsync();
        try
        {
            await _repos.GetRepository<RecurringPayment>()
                .AddAsync(recurringPayment, saveNow: false);
            
            await _repos.GetRepository<RecurringPaymentRate>()
                .AddAsync(rpRate, saveNow: false);
            
            await _repos.CommitTransactionAsync();
            return true;
        }
        catch (Exception ex)
        {
            await _repos.RollbackTransactionAsync();
            _logger.LogError(ex, "Unable to create recurring payment with its initial rate.");
            return false;
        }
    }

    public async Task<bool> TryUpdateRecurringPayment(RecurringPayment recurringPayment, ModelStateWrapper modelState)
    {
        await ValidateRecurringPayment(recurringPayment, modelState);
        if (!modelState.IsValid)
            return false;
        
        await _repos.GetRepository<RecurringPayment>()
            .UpdateAsync(recurringPayment);
        return true;
    }

    public async Task<bool> TryDeleteRecurringPayment(string recurringPaymentId)
    {
        var rp = await QueryRecurringPayments(null, false)
            .FirstOrDefaultAsync(r => r.Id == recurringPaymentId);
        return rp != null && await TryDeleteRecurringPayment(rp);
    }

    public async Task<bool> TryDeleteRecurringPayment(RecurringPayment recurringPayment)
    {
        //Check entity is owned by current user
        recurringPayment.ValidateOwnership(_userInfo);
        
        var rates = await QueryRecurringPaymentRates(false, true, recurringPayment.Id)
            .ToListAsync();

        await _repos.BeginTransactionAsync();
        try
        {
            await _repos.GetRepository<RecurringPaymentRate>()
                .SoftDeleteRangeAsync(rates, saveNow: false);
            
            await _repos.GetRepository<RecurringPayment>()
                .SoftDeleteAsync(recurringPayment, saveNow: false);
            
            await _repos.CommitTransactionAsync();
            return true;
        }
        catch (Exception ex)
        {
            await _repos.RollbackTransactionAsync();
            _logger.LogError(ex, "Unable to soft delete recurring payment {Id} and it's rates.", recurringPayment.Id);
            return false;
        }
    }

    #endregion
}