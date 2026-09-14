using JC.Core.Models;
using Microsoft.Extensions.Caching.Memory;

namespace Finance_Horizon.Services.Reports;

/// <summary>
/// Data reports are built from, loaded once per user and held for a few minutes.
/// </summary>
/// <remarks>
/// Held for a fixed five minutes from loading, however often it is read in between, and never cleared early. Reports
/// can therefore lag a change by up to that long, which is accepted so that no service that writes has to know reports
/// exist. A sliding expiry would never refresh for someone actively using a report.
/// <para>
/// The user is read when the data is asked for rather than when the cache is constructed, so it does not matter
/// whether the identity middleware had run by the time this was resolved.
/// </para>
/// </remarks>
public abstract class ReportBaseCache<TData> 
    where TData : class
{
    private const string CacheKeyPrefix = "Report:";
    private readonly TimeSpan _lifetime = TimeSpan.FromMinutes(5);

    private readonly IMemoryCache _cache;
    private readonly IUserInfo _userInfo;

    protected ReportBaseCache(IMemoryCache cache,
        IUserInfo userInfo)
    {
        _cache = cache;
        _userInfo = userInfo;
    }

    /// <summary>Which data this is, as it appears in the cache key.</summary>
    protected abstract string DataName { get; }

    /// <summary>Reads the data from the database. Only called when nothing is cached for the user.</summary>
    protected abstract Task<TData> Load();

    public async Task<TData> Get()
    {
        // Refused outright rather than caching an empty result under a key every caller without a user would share
        if (string.IsNullOrWhiteSpace(_userInfo.UserId))
            throw new InvalidOperationException("Report data can only be read for a signed-in user.");

        var data = await _cache.GetOrCreateAsync($"{CacheKeyPrefix}{DataName}:{_userInfo.UserId}", entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = _lifetime;
            return Load();
        });

        return data ?? throw new InvalidOperationException($"{DataName} report data could not be loaded.");
    }
}
