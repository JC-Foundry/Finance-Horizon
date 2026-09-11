using FH.Data.Models;

namespace Finance_Horizon.Services.Snapshots;

/// <summary>
/// One pass through the accounts for a month: the open window's, or an earlier month being filled in.
/// </summary>
/// <remarks>
/// The snapshot pages work against a run without caring which kind it is. Runs come from
/// <see cref="SnapshotRecordService.GetRun"/>, which decides what a run may contain.
/// </remarks>
public sealed class SnapshotRun
{
    public SnapshotRun(DateTime period, IReadOnlyList<SnapshotRecordEntry> entries, string? sessionKey)
    {
        Period = period;
        Entries = entries;
        SessionKey = sessionKey;
    }

    /// <summary>The month being recorded, as the first day of that month.</summary>
    public DateTime Period { get; }

    /// <summary>Every account for the month in list order, and whether it still needs a snapshot.</summary>
    public IReadOnlyList<SnapshotRecordEntry> Entries { get; }

    /// <summary>The session behind an earlier month. Null for the open window.</summary>
    public string? SessionKey { get; }

    public bool IsHistorical => SessionKey != null;

    public bool HasAccounts => Entries.Count > 0;

    public int RecordedCount => Entries.Count(e => !e.IsSnapshotRequired);

    public bool IsComplete => HasAccounts && RecordedCount == Entries.Count;

    /// <summary>
    /// The account asked for, if it still needs a snapshot, or the first account still waiting when none is
    /// asked for.
    /// </summary>
    public FinanceAccount? FindRequired(string? accountId = null)
        => Entries.Where(e => e.IsSnapshotRequired)
            .Select(e => e.Account)
            .FirstOrDefault(a => string.IsNullOrWhiteSpace(accountId) || a.Id == accountId);

    /// <summary>
    /// The next account still needing a snapshot after the given one in the list, or null at the end of it.
    /// </summary>
    /// <remarks>
    /// Searches forward only, so a skipped account is not offered again on the same pass. It waits for the
    /// next pass, which starts from the top. An account not in the list has no position to search from and
    /// also gives null.
    /// </remarks>
    public FinanceAccount? FindRequiredAfter(string accountId)
        => Entries.SkipWhile(e => e.Account.Id != accountId)
            .Skip(1)
            .FirstOrDefault(e => e.IsSnapshotRequired)
            ?.Account;

    /// <summary>Where an account sits in the list, counting from one, or zero when it is not in it.</summary>
    public int PositionOf(string accountId)
        => Entries.Select(e => e.Account.Id).ToList().IndexOf(accountId) + 1;
}
