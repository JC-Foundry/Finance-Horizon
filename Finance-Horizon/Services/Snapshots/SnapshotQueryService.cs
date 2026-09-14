using FH.Data.Helpers;
using FH.Data.Models;
using FH.Data.Models.Snapshots;
using Finance_Horizon.Models;
using JC.Core.Enums;
using JC.Core.Extensions;
using JC.Core.Services.DataRepositories;
using Microsoft.EntityFrameworkCore;

namespace Finance_Horizon.Services.Snapshots;

public class SnapshotQueryService
{
    private readonly IRepositoryManager _repos;

    public SnapshotQueryService(IRepositoryManager repos)
    {
        _repos = repos;
    }

    private IQueryable<T> QuerySnapshots<T>(SnapshotKey? key, bool asNoTracking, bool includeAccount)
        where T : SnapshotBase
    {
        var query = _repos.GetRepository<T>()
            .AsQueryable().FilterDeleted(DeletedQueryType.OnlyActive);

        if (asNoTracking)
            query = query.AsNoTracking();
        
        if (includeAccount)
            query = query.Include(s => s.Account);

        if (key == null) 
            return query;
        
        if(key.IsComplete)
            return query.Where(s => s.AccountId == key.AccountId && s.SnapshotYear == key.Year && s.SnapshotMonth == key.Month);
        
        if(key.HasYear)
            query = query.Where(s => s.SnapshotYear == key.Year);
        
        if(key.HasMonth)
            query = query.Where(s => s.SnapshotMonth == key.Month);
        
        if(key.HasAccountId)
            query = query.Where(s => s.AccountId == key.AccountId);

        return query;
    }
    
    internal IQueryable<AccountSnapshot> QueryAccountSnapshots(SnapshotKey? key, bool asNoTracking, bool includeAccount)
        => QuerySnapshots<AccountSnapshot>(key, asNoTracking, includeAccount);
    
    internal IQueryable<CreditSnapshot> QueryCreditSnapshots(SnapshotKey? key, bool asNoTracking, bool includeAccount)
        => QuerySnapshots<CreditSnapshot>(key, asNoTracking, includeAccount);

    internal async Task<IReadOnlyList<T>> GetSnapshotsForThisMonth<T>(SnapshotSettings settings, bool asNoTracking, bool includeAccount, params IEnumerable<string> accountIds)
        where T : SnapshotBase
    {
        var period = DateHelper.GetSnapshotPeriod(settings);
        return await GetSnapshotsForPeriod<T>((ushort)period.Year, (ushort)period.Month, asNoTracking, includeAccount, accountIds);
    }

    internal async Task<IReadOnlyList<T>> GetSnapshotsForPeriod<T>(ushort year, ushort month, bool asNoTracking, bool includeAccount, params IEnumerable<string>? accountIds)
        where T : SnapshotBase
        => await QuerySnapshots<T>(SnapshotKey.DateFilter(year, month), asNoTracking, includeAccount)
            .Where(s => accountIds == null || accountIds.Contains(s.AccountId))
            .ToListAsync();
    
    internal async Task<IReadOnlyList<T>> GetSnapshotsForPeriod<T>(ushort year, bool asNoTracking, bool includeAccount, params IEnumerable<string>? accountIds)
        where T : SnapshotBase
        => await QuerySnapshots<T>(SnapshotKey.YearFilter(year), asNoTracking, includeAccount)
            .Where(s => accountIds == null || accountIds.Contains(s.AccountId))
            .OrderBy(s => s.SnapshotMonth)
            .ToListAsync();
    
    /// <summary>
    /// Every note recorded against the given accounts, oldest first.
    /// </summary>
    /// <remarks>
    /// Notes carry no ownership filter of their own, so the ids must come from an owner-scoped query. Given ids taken from
    /// the user's own accounts, another user's notes cannot appear.
    /// </remarks>
    internal async Task<List<SnapshotNote>> GetNotesForAccounts(IEnumerable<string> accountIds)
    {
        var ids = accountIds.ToList();
        if (ids.Count == 0)
            return [];

        return await _repos.GetRepository<SnapshotNote>()
            .AsQueryable().AsNoTracking()
            .FilterDeleted(DeletedQueryType.OnlyActive)
            .Where(n => ids.Contains(n.AccountId))
            .OrderBy(n => n.CreatedUtc)
            .ToListAsync();
    }

    internal async Task<T?> GetSnapshot<T>(SnapshotKey key, bool asNoTracking, bool includeAccount)
        where T : SnapshotBase
        => !key.IsComplete 
            ? throw new InvalidOperationException("Snapshot key must be complete to retrieve a snapshot.") 
            : await QuerySnapshots<T>(key, asNoTracking, includeAccount).FirstOrDefaultAsync();

    /// <summary>
    /// Fills <see cref="SnapshotBase.Notes"/> on each snapshot, oldest note first.
    /// </summary>
    /// <remarks>
    /// Notes have no relationship EF can load, so they come from a second query and are paired with their
    /// snapshot by account, year and month. EF cannot translate a match on all three columns together, so
    /// the database narrows by account and year range and the exact pairing happens here.
    /// <para>
    /// Notes carry no ownership filter of their own. They are only reached through account ids taken from
    /// snapshots, which were loaded through the owner-scoped query, so another user's notes cannot appear.
    /// </para>
    /// </remarks>
    internal async Task LoadNotes<T>(IReadOnlyCollection<T> snapshots)
        where T : SnapshotBase
    {
        if (snapshots.Count == 0)
            return;

        var accountIds = snapshots.Select(s => s.AccountId).Distinct().ToList();
        var fromYear = snapshots.Min(s => s.SnapshotYear);
        var toYear = snapshots.Max(s => s.SnapshotYear);

        var notes = await _repos.GetRepository<SnapshotNote>()
            .AsQueryable().AsNoTracking()
            .FilterDeleted(DeletedQueryType.OnlyActive)
            .Where(n => accountIds.Contains(n.AccountId)
                        && n.SnapshotYear >= fromYear && n.SnapshotYear <= toYear)
            .OrderBy(n => n.CreatedUtc)
            .ToListAsync();

        var notesBySnapshot = notes.ToLookup(n => (n.AccountId, n.SnapshotYear, n.SnapshotMonth));
        foreach (var snapshot in snapshots)
            snapshot.Notes = notesBySnapshot[(snapshot.AccountId, snapshot.SnapshotYear, snapshot.SnapshotMonth)].ToList();
    }
}
