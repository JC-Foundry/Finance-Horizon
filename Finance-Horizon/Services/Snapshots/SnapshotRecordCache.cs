using FH.Data.Enums;
using FH.Data.Helpers;
using FH.Data.Models;
using FH.Data.Models.Snapshots;
using JC.Core.Models;
using Microsoft.Extensions.Caching.Memory;

namespace Finance_Horizon.Services.Snapshots;

public record SnapshotRecordEntry(FinanceAccount Account, bool IsSnapshotRequired);

//This cache stores which accounts still require a snapshot to be recorded
public class SnapshotRecordCache
{
    private Lock _lock = new();
    private readonly AppSettingsService _settings;
    private readonly AccountsService _accounts;
    private readonly SnapshotQueryService _snapshots;
    private readonly IMemoryCache _cache;
    private readonly string _cacheKey;
    private readonly TimeSpan _cacheDuration = TimeSpan.FromHours(24);

    // The entries and when they stop being valid, kept together so an update can put the entries back
    // without pushing the expiry out past a window opening.
    private sealed record CachedRecords(IReadOnlyList<SnapshotRecordEntry> Entries, DateTimeOffset ExpiresAt);

    public SnapshotRecordCache(AppSettingsService settings,
        AccountsService accounts,
        SnapshotQueryService snapshots,
        IMemoryCache cache,
        IUserInfo userInfo)
    {
        _settings = settings;
        _accounts = accounts;
        _snapshots = snapshots;
        _cache = cache;
        _cacheKey = $"RecordSnapshots__{userInfo.UserId}";
    }

    public async Task<IReadOnlyList<SnapshotRecordEntry>> GetSnapshotRecords()
        => (await GetCachedRecords()).Entries;

    private async Task<CachedRecords> GetCachedRecords()
    {
        if (_cache.TryGetValue(_cacheKey, out CachedRecords? cached)
            && cached != null)
            return cached;

        var snapshotSettings = await _settings.GetSnapshotSettings();

        //Every answer below belongs to the open window, so the entry must not outlive it. Worked out before the
        //snapshots are read, so a load that runs across the opening expires at once instead of holding the
        //old window's answers for a day.
        var nextOpening = new DateTimeOffset(DateHelper.GetNextWindowOpening(snapshotSettings));
        var dayFromNow = DateTimeOffset.Now.Add(_cacheDuration);
        var expiresAt = nextOpening < dayFromNow ? nextOpening : dayFromNow;

        //An account opened after the window's month has no position to record for it. Every account here is open,
        //so only the date opened can rule one out, but the check is shared so there is one definition of what a
        //month asks about.
        var openWindow = DateHelper.GetSnapshotPeriod(snapshotSettings);
        var accounts = (await _accounts.GetFinanceAccountEntities())
            .Where(a => AccountsService.IsAskedAbout(a, (ushort)openWindow.Year, (ushort)openWindow.Month,
                snapshotSettings))
            .ToList();

        var accountIds = accounts.Where(a => a.AccountType.IsAccount())
            .Select(a => a.Id).ToList();
        var creditIds = accounts.Where(a => a.AccountType.IsCredit())
            .Select(a => a.Id).ToList();

        var accountSnapshots =
            await _snapshots.GetSnapshotsForThisMonth<AccountSnapshot>(snapshotSettings, true, false, accountIds);
        var creditSnapshots = 
            await _snapshots.GetSnapshotsForThisMonth<CreditSnapshot>(snapshotSettings, true, false, creditIds);

        var requiredSnapshots = accounts.Select(a =>
        {
            var isCredit = a.AccountType.IsCredit();
            var hasSnapshot = isCredit
                ? creditSnapshots.Any(cs => cs.AccountId == a.Id)
                : accountSnapshots.Any(s => s.AccountId == a.Id);
            return new SnapshotRecordEntry(a, !hasSnapshot);
        }).ToList();

        cached = new CachedRecords(requiredSnapshots, expiresAt);
        _cache.Set(_cacheKey, cached, expiresAt);
        return cached;
    }

    public async Task<IReadOnlyList<SnapshotRecordEntry>> GetRequiredSnapshots()
    {
        var entries = await GetSnapshotRecords();
        return entries.Where(e => e.IsSnapshotRequired).ToList();
    }
    
    public async Task<IReadOnlyList<SnapshotRecordEntry>> GetCompletedSnapshots()
    {
        var entries = await GetSnapshotRecords();
        return entries.Where(e => !e.IsSnapshotRequired).ToList();
    }

    public async Task<bool> TryUpdateEntry(string accountId, bool isSnapshotRequired = false)
    {
        var cached = await GetCachedRecords();
        var entry = cached.Entries.FirstOrDefault(e => e.Account.Id == accountId);
        if(entry == null)
            return false;

        lock (_lock)
        {
            var updated = cached.Entries
                .Select(e => e.Account.Id == accountId
                    ? e with { IsSnapshotRequired = isSnapshotRequired }
                    : e)
                .ToList();
            //The original expiry rather than a fresh one, so recording cannot carry the entry past a window opening
            _cache.Set(_cacheKey, cached with { Entries = updated }, cached.ExpiresAt);
        }
        
        return true;
    }
    
    public void Invalidate() 
        => _cache.Remove(_cacheKey);
}
