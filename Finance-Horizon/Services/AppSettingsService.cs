using FH.Data.Models;
using Finance_Horizon.Models;
using JC.Core.Enums;
using JC.Core.Extensions;
using JC.Core.Models;
using JC.Core.Services.DataRepositories;
using JC.Web.UI.Helpers;
using Microsoft.EntityFrameworkCore;

namespace Finance_Horizon.Services;

public class AppSettingsService
{
    private readonly IRepositoryManager _repos;
    private readonly IUserInfo _userInfo;

    public AppSettingsService(IRepositoryManager repos,
        IUserInfo userInfo)
    {
        _repos = repos;
        _userInfo = userInfo;
    }

    #region Settings Enforcement/Queries

    public async Task<SnapshotSettings> GetSnapshotSettings()
    {
        var settings = await GetAppSettings();
        return new SnapshotSettings(settings.SnapshotDay, settings.OffsetSnapshotMonth);
    }
    
    public async Task<bool> GetSendEmailNotifications()
    {
        var settings = await GetAppSettings();
        return settings.EmailNotificationsEnabled;
    }

    public async Task<bool> GetRecordAfterPayDay()
    {
        var settings = await GetAppSettings();
        return settings.RecordAfterPayDay;
    }

    #endregion
    
    
    #region Settings Page/Methods

    public async Task<ApplicationSettings> GetAppSettings()
    {
        //ApplicationSettings implements IOwnership, so global query auto-filters to current user
        var settings = await _repos.GetRepository<ApplicationSettings>()
            .AsQueryable().FirstOrDefaultAsync();
        if (settings != null) return settings;
        
        //If no settings found, create a new one with defaults
        settings = new ApplicationSettings(_userInfo.UserId);
        await _repos.GetRepository<ApplicationSettings>()
            .AddAsync(settings);
        return settings;
    }

    public async Task<bool> TryUpdateSnapshotDay(ushort snapshotDay, ModelStateWrapper modelState)
    {
        if(snapshotDay is < 1 or > 31)
        {
            modelState.AddModelError("SnapshotDay", "Snapshot day must be between 1 and 31");
            return false;
        }
        
        var settings = await GetAppSettings();
        settings.SnapshotDay = snapshotDay;
        await _repos.GetRepository<ApplicationSettings>()
            .UpdateAsync(settings);
        return true;
    }

    public async Task UpdateOffsetSnapshotMonth(bool offsetSnapshotMonth)
    {
        var settings = await GetAppSettings();
        settings.OffsetSnapshotMonth = offsetSnapshotMonth;
        await _repos.GetRepository<ApplicationSettings>()
            .UpdateAsync(settings);
    }
    
    public async Task UpdateEmailNotificationsEnabled(bool emailNotificationsEnabled)
    {
        var settings = await GetAppSettings();
        settings.EmailNotificationsEnabled = emailNotificationsEnabled;
        await _repos.GetRepository<ApplicationSettings>()
            .UpdateAsync(settings);
    }
    
    public async Task UpdateRecordAfterPayDay(bool recordAfterPayDay)
    {
        var settings = await GetAppSettings();
        settings.RecordAfterPayDay = recordAfterPayDay;
        await _repos.GetRepository<ApplicationSettings>()
            .UpdateAsync(settings);
    }

    #endregion
    
    
}