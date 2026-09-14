using FH.Data.Models;
using Finance_Horizon.Helpers;
using Finance_Horizon.Models.ViewModels;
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
        bool includeNonActive, params string[] recurringPaymentIds)
    {
        var query = _repos.GetRepository<RecurringPaymentRate>()
            .AsQueryable().FilterDeleted(DeletedQueryType.OnlyActive)
            .Where(r => recurringPaymentIds.Contains(r.RecurringPaymentId));
        
        if(!includeNonActive)
            query = query.Where(r => r.EffectiveFrom.Date <= DateTime.UtcNow.Date 
                                     && (!r.EffectiveTo.HasValue || r.EffectiveTo.Value.Date >= DateTime.UtcNow.Date));
        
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
    
    public async Task<RecurringPayment?> GetRecurringPaymentEntity(string recurringPaymentId)
        => await QueryRecurringPayments(null, false)
            .FirstOrDefaultAsync(rp => rp.Id == recurringPaymentId);

    public async Task<RecurringPaymentRate?> GetCurrentRecurringPaymentRateEntity(string recurringPaymentId)
    {
        var rp = await GetRecurringPaymentEntity(recurringPaymentId);
        if (rp == null)
            return null;
        
        return await QueryRecurringPaymentRates(false, false, rp.Id)
            .OrderByDescending(r => r.EffectiveFrom)
            .FirstOrDefaultAsync();
    }

    /// <summary>
    /// Every recurring payment, deleted ones included, with its linked account, for reporting.
    /// </summary>
    /// <remarks>
    /// Deleting a payment cancels it, and reports still show what it cost up to then, so deleted payments are wanted
    /// here rather than filtered out.
    /// </remarks>
    public async Task<List<RecurringPayment>> GetRecurringPaymentEntitiesIncludingDeleted()
        => await _repos.GetRepository<RecurringPayment>()
            .AsQueryable().AsNoTracking()
            .Include(r => r.Account)
            .OrderBy(r => r.Name)
            .ToListAsync();

    /// <summary>
    /// Every rate for the given payments, past and future, oldest first.
    /// </summary>
    /// <remarks>
    /// Rates deleted on their own were entered by mistake, and stay out. Rates carry no ownership filter of their own, so
    /// the ids must come from an owner-scoped query of payments.
    /// </remarks>
    public async Task<List<RecurringPaymentRate>> GetRateEntitiesIncludingHistory(params string[] recurringPaymentIds)
        => await QueryRecurringPaymentRates(true, true, recurringPaymentIds)
            .ToListAsync();

    #endregion



    #region Recurring Payment CRUD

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

        //Every report works out a payment's cost from its frequency, so one that is not a real frequency is refused
        if(!Enum.IsDefined(recurringPayment.Occurrence))
            modelState.AddModelError(nameof(recurringPayment.Occurrence), "Choose how often this payment is made.");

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
        //Start the rate immediately (no dateTime passed in)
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
        var rp = await GetRecurringPaymentEntity(recurringPaymentId);
        return rp != null && await TryDeleteRecurringPayment(rp);
    }

    public async Task<bool> TryDeleteRecurringPayment(RecurringPayment recurringPayment)
    {
        //Check entity is owned by current user
        recurringPayment.ValidateOwnership(_userInfo);

        //Rates are left alone. Deleting a payment cancels it, and reports still read its rates up to the day it was
        //deleted, so a deleted rate only ever means one entered by mistake. Settings only reaches rates through an active
        //payment, so a deleted payment's rates stay out of sight there, while reports read them on purpose.
        //A single soft delete, so no transaction: nothing else changes.
        await _repos.GetRepository<RecurringPayment>()
            .SoftDeleteAsync(recurringPayment);
        return true;
    }

    #endregion



    #region Rates CRUD

    public async Task ValidateRate(RecurringPaymentRate recurringPaymentRate, ModelStateWrapper modelState, bool validatingNewRate = true)
    {
        //ValidatingNewRate when true populates modelState with all errors.
        //When false, only the date errors are populated;
        //since the rate was already validated and only the effective to date was changed.
        if (validatingNewRate)
        {
            //Recheck recurring payment in-case it became invalid since last check
            var valid = await _repos.GetRepository<RecurringPayment>()
                .AsQueryable().FilterDeleted(DeletedQueryType.OnlyActive)
                .AnyAsync(rp => rp.Id == recurringPaymentRate.RecurringPaymentId);
            if(!valid)
                modelState.AddModelError(nameof(recurringPaymentRate.RecurringPaymentId), "The selected recurring payment is invalid.");
            
            if(recurringPaymentRate.Amount <= 0)
                //Cannot have a negative rate (monthly income/payments would be new feature, modelled separately)
                modelState.AddModelError(nameof(recurringPaymentRate.Amount), "The amount must be greater than zero.");
        }
        
        if(recurringPaymentRate.EffectiveFrom > recurringPaymentRate.EffectiveTo && validatingNewRate)
            modelState.AddModelError(nameof(recurringPaymentRate.EffectiveTo), "The effective to date must be after the effective from date.");
        else if (recurringPaymentRate.EffectiveFrom > recurringPaymentRate.EffectiveTo)
            //Add model error -- this happens when the new rate starts on the same day the current rate started
            //E.g., start=08/09/2026 for both, current's end=07/09/2026 - which is invalid, start must be after end
            modelState.AddModelError(string.Empty, "Unable to create a new recurring payment rate while the current rate has just started.");
        
    }

    public async Task<bool> TryCreateNewRate(string recurringPaymentId, RecurringPaymentRate recurringPaymentRate, ModelStateWrapper modelState)
    {
        //method grabs recurring payment entity to check it exists
        var currentRate = await GetCurrentRecurringPaymentRateEntity(recurringPaymentId);
        if(currentRate == null)
        {
            modelState.AddModelError(nameof(recurringPaymentRate.RecurringPaymentId), "The selected recurring payment is invalid.");
            return false;
        }

        if (currentRate.EffectiveTo.HasValue)
        {
            //The current rate has already had end set. Check there are no conflicting future rates:
            var future = await QueryRecurringPaymentRates(true, true, recurringPaymentId)
                .Where(r => r.EffectiveFrom > currentRate.EffectiveTo.Value)
                .ToListAsync();
            if (future.Count != 0)
            {
                modelState.AddModelError(nameof(recurringPaymentRate.EffectiveFrom), 
                    "There is a future rate that conflicts with this rate. You must wait until this rate becomes active before creating a new one");
                return false;
            }
            
            //Otherwise continue, state of current is invalid (should not have end set when no future rates)
            //so, it will correctly fix the end date below by pinning it to this new rate's from/start.
        }
        
        if(currentRate.EffectiveFrom.Date >= recurringPaymentRate.EffectiveFrom.Date)
        {
            modelState.AddModelError(nameof(recurringPaymentRate.EffectiveFrom), 
                "The new rate cannot start before the current rate");
            return false;
        }
        
        //End the current rate to the day before the new rate starts
        currentRate.EndRate(recurringPaymentRate.EffectiveFrom.AddDays(-1));
        
        //Revalidate the current rate -- unable to start a new rate when the current rate has just started
        await ValidateRate(currentRate, modelState, false);
        if (!modelState.IsValid)
            return false;
        
        //Bind the new rate to the recurring payment (already validated as existing from fetching current rate)
        recurringPaymentRate.RecurringPaymentId = recurringPaymentId;
        await ValidateRate(recurringPaymentRate, modelState);
        if(!modelState.IsValid)
            return false;
        
        await _repos.BeginTransactionAsync();
        try
        {
            await _repos.GetRepository<RecurringPaymentRate>()
                .UpdateAsync(currentRate, saveNow: false);
            
            await _repos.GetRepository<RecurringPaymentRate>()
                .AddAsync(recurringPaymentRate, saveNow: false);
            
            await _repos.CommitTransactionAsync();
            return true;
        }
        catch (Exception ex)
        {
            await _repos.RollbackTransactionAsync();
            _logger.LogError(ex, "Unable to create new recurring payment rate.");
            return false;
        }
    }

    public async Task<bool> TryCreateAndStartNewRate(string recurringPaymentId, RecurringPaymentRate recurringPaymentRate, ModelStateWrapper modelState)
    {
        recurringPaymentRate.StartRate();
        return await TryCreateNewRate(recurringPaymentId, recurringPaymentRate, modelState);
    }

    /// <summary>
    /// Records a rate over a past period that currently has none, closing a gap in the history.
    /// </summary>
    /// <remarks>
    /// Unlike <see cref="TryCreateNewRate"/> this never re-ends a neighbouring rate. The period has to
    /// already be free, so the insert cannot rewrite a period the user has previously recorded.
    /// </remarks>
    public async Task<bool> TryCreateHistoricalRate(string recurringPaymentId, RecurringPaymentRate recurringPaymentRate, ModelStateWrapper modelState)
    {
        //Resolved through the payment so ownership is enforced -- rates carry no query filter of their own
        var rp = await GetRecurringPaymentEntity(recurringPaymentId);
        if (rp == null)
        {
            modelState.AddModelError(nameof(recurringPaymentRate.RecurringPaymentId), "The selected recurring payment is invalid.");
            return false;
        }

        recurringPaymentRate.RecurringPaymentId = rp.Id;

        //A past rate is a closed period. Left open it would compete with the active rate, and the
        //overlap check below cannot compare a period with no end.
        if (!recurringPaymentRate.EffectiveTo.HasValue)
        {
            modelState.AddModelError(nameof(recurringPaymentRate.EffectiveTo),
                "An end date is required when recording a rate for a past period.");
            return false;
        }

        //Anything still running belongs to TryCreateNewRate, which ends the rate it replaces
        if (recurringPaymentRate.EffectiveTo.Value.Date >= DateTime.UtcNow.Date)
        {
            modelState.AddModelError(nameof(recurringPaymentRate.EffectiveTo),
                "A past rate must have ended before today.");
            return false;
        }

        await ValidateRate(recurringPaymentRate, modelState);
        if (!modelState.IsValid)
            return false;

        var from = recurringPaymentRate.EffectiveFrom.Date;
        var to = recurringPaymentRate.EffectiveTo.Value.Date;

        //Two periods overlap when each starts on or before the other ends; an open rate never ends, so
        //only its start is compared. Every rate is checked rather than only the closed ones, since a
        //backdated period can run into the active rate just as easily as into a historical one.
        var overlaps = await QueryRecurringPaymentRates(true, true, rp.Id)
            .AnyAsync(r => r.EffectiveFrom.Date <= to
                           && (!r.EffectiveTo.HasValue || from <= r.EffectiveTo.Value.Date));
        if (overlaps)
        {
            modelState.AddModelError(nameof(recurringPaymentRate.EffectiveFrom),
                "This period overlaps a rate that already exists. A past rate can only be recorded where the history has a gap.");
            return false;
        }

        //A single insert, so no transaction: nothing else changes.
        await _repos.GetRepository<RecurringPaymentRate>()
            .AddAsync(recurringPaymentRate);
        return true;
    }

    public async Task<bool> TryDeleteHistoricalRate(string recurringPaymentId, string rateId)
    {
        var rp = await GetRecurringPaymentEntity(recurringPaymentId);
        if (rp == null) return false;
        
        var rate = await QueryRecurringPaymentRates(false, true, rp.Id)
            //Can only delete a historical rate that has already ended; never the current active rate
            .FirstOrDefaultAsync(r => r.Id == rateId 
                                      && r.EffectiveTo.HasValue 
                                      && r.EffectiveTo.Value.Date < DateTime.UtcNow.Date);
        return rate != null && await TryDeleteHistoricalRate(rp, rate);
    }

    public async Task<bool> TryDeleteHistoricalRate(RecurringPayment recurringPayment, RecurringPaymentRate recurringPaymentRate)
    {
        //Check rp is owned by current user, and that rate belongs to this rp and is not active/already ended:
        recurringPayment.ValidateOwnership(_userInfo);
        if(recurringPaymentRate.RecurringPaymentId != recurringPayment.Id 
           || !recurringPaymentRate.EffectiveTo.HasValue 
           || recurringPaymentRate.EffectiveTo.Value.Date >= DateTime.UtcNow.Date)
            return false;

        await _repos.GetRepository<RecurringPaymentRate>()
            .SoftDeleteAsync(recurringPaymentRate);
        return true;   
    }

    public async Task<bool> TryDeleteFutureRate(string recurringPaymentId, string rateId)
    {
        var rp = await GetRecurringPaymentEntity(recurringPaymentId);
        if (rp == null) return false;

        //Query to get the current active rate, and the requested future rate to delete
        var today = DateTime.UtcNow.Date;
        var rates = await QueryRecurringPaymentRates(false, true, rp.Id)
            .Where(r => (r.Id == rateId && r.EffectiveFrom.Date > today)
                        || (r.EffectiveFrom.Date <= today && r.EffectiveTo.HasValue && r.EffectiveTo.Value.Date >= today))
            .ToListAsync();
        var current = rates.FirstOrDefault(r => r.EffectiveFrom.Date <= today
                                                && r.EffectiveTo.HasValue 
                                                && r.EffectiveTo.Value.Date >= today);
        var future = rates.FirstOrDefault(r => r.Id == rateId && r.EffectiveFrom.Date > today);
        if (current == null || future == null)
            return false;
        
        return await TryDeleteFutureRate(rp, future, current);
    }

    public async Task<bool> TryDeleteFutureRate(RecurringPayment recurringPayment, RecurringPaymentRate recurringPaymentRate, RecurringPaymentRate closingCurrentRate)
    {
        recurringPayment.ValidateOwnership(_userInfo);
        
        //Block delete when:
        //- the rates do not belong to this recurring payment
        //- the rate to re-open (currently closing when new future rate becomes active) is not the current rate
        //- the rate to delete is not in the future
        if (closingCurrentRate.RecurringPaymentId != recurringPayment.Id
            || recurringPaymentRate.RecurringPaymentId != recurringPayment.Id
            || closingCurrentRate.EffectiveFrom.Date > DateTime.UtcNow.Date 
            || !closingCurrentRate.EffectiveTo.HasValue 
            || closingCurrentRate.EffectiveTo.Value.Date < DateTime.UtcNow.Date
            || recurringPaymentRate.EffectiveFrom.Date <= DateTime.UtcNow.Date)
            return false;

        //re-open the current closing rate:
        closingCurrentRate.ReOpen();
        
        await _repos.BeginTransactionAsync();
        try
        {
            await _repos.GetRepository<RecurringPaymentRate>()
                .UpdateAsync(closingCurrentRate, saveNow: false);
            
            await _repos.GetRepository<RecurringPaymentRate>()
                .SoftDeleteAsync(recurringPaymentRate, saveNow: false);
            
            await _repos.CommitTransactionAsync();
            return true;
        }
        catch (Exception ex)
        {
            await _repos.RollbackTransactionAsync();
            _logger.LogError(ex, "Unable to delete future rate {FutureId} and re-open the current rate {CloseId}",
                recurringPaymentRate.Id, closingCurrentRate.Id);
            return false;
        }
    }

    #endregion
}