using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Caching.Memory;

namespace Finance_Horizon.Services.Snapshots;

/// <summary>An earlier month someone has started filling in.</summary>
public sealed record HistoricalSnapshotSession(string OwnerId, ushort Year, ushort Month);

/// <summary>
/// The earlier months being filled in, each behind a random key that the snapshot pages carry in place of a
/// year and month.
/// </summary>
/// <remarks>
/// A session holds only who started it and which month. Which accounts belong to that month, and which are
/// already recorded, is worked out afresh each time it is used, so nothing here goes stale when accounts or
/// snapshots change. An unknown key means the month has to be chosen again.
/// <para>
/// A singleton over the shared memory cache. A session left unused expires on its own, and a restart ends
/// them all.
/// </para>
/// </remarks>
public class HistoricalSnapshotSessions
{
    private const string CacheKeyPrefix = "HistoricalSnapshotSession__";

    private readonly IMemoryCache _cache;
    private readonly TimeSpan _idleExpiry = TimeSpan.FromHours(2);

    public HistoricalSnapshotSessions(IMemoryCache cache)
    {
        _cache = cache;
    }

    /// <summary>Starts a session for a month and returns its key.</summary>
    public string Start(string ownerId, ushort year, ushort month)
    {
        var key = Guid.NewGuid().ToString();
        _cache.Set(CacheKeyPrefix + key,
            new HistoricalSnapshotSession(ownerId, year, month),
            new MemoryCacheEntryOptions { SlidingExpiration = _idleExpiry });
        return key;
    }

    /// <summary>
    /// Finds a session belonging to the given owner. False when the key is unknown, the session has expired, or it
    /// belongs to someone else. Reading a session keeps it alive.
    /// </summary>
    public bool TryGet(string key, string ownerId, [NotNullWhen(true)] out HistoricalSnapshotSession? session)
    {
        if (_cache.TryGetValue(CacheKeyPrefix + key, out HistoricalSnapshotSession? found)
            && found != null
            && string.Equals(found.OwnerId, ownerId, StringComparison.Ordinal))
        {
            session = found;
            return true;
        }

        session = null;
        return false;
    }
}
