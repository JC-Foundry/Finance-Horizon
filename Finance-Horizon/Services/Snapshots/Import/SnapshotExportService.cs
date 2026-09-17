using FH.Data.Models.Snapshots;
using Finance_Horizon.Models;
using Finance_Horizon.Models.Import;
using Microsoft.EntityFrameworkCore;

namespace Finance_Horizon.Services.Snapshots.Import;

/// <summary>
/// Copies out what has been recorded, laid out exactly as an import file is.
/// </summary>
/// <remarks>
/// The same lines as the file Import History hands out, with the figures filled in, so a copy can be imported as it is.
/// Everything recorded is in it, closed accounts and the open window included: the importer passes over what it can never
/// record rather than refusing the file for it.
/// </remarks>
public class SnapshotExportService
{
    private readonly SnapshotQueryService _snapshots;

    public SnapshotExportService(SnapshotQueryService snapshots)
    {
        _snapshots = snapshots;
    }

    /// <summary>
    /// A copy of everything recorded, for one account or for every account.
    /// </summary>
    /// <param name="accountId">One account, or null for every account.</param>
    /// <remarks>
    /// Oldest month first, and within a month in the order accounts are listed everywhere else, as the file to fill in
    /// is.
    /// </remarks>
    public async Task<SnapshotExport> GetExport(string? accountId)
    {
        var key = string.IsNullOrWhiteSpace(accountId) ? null : SnapshotKey.AccountFilter(accountId);

        // With their accounts, closed ones included, since every line names the account it is for
        var accountSnapshots = await _snapshots.QueryAccountSnapshots(key, true, true).ToListAsync();
        var creditSnapshots = await _snapshots.QueryCreditSnapshots(key, true, true).ToListAsync();

        await _snapshots.LoadNotes(accountSnapshots);
        await _snapshots.LoadNotes(creditSnapshots);

        var rows = accountSnapshots
            .Concat<SnapshotBase>(creditSnapshots)
            .OrderBy(s => s.SnapshotYear)
            .ThenBy(s => s.SnapshotMonth)
            .ThenBy(s => s.Account.AccountType)
            .ThenBy(s => s.Account.Name)
            .Select(s => new SnapshotImport(s))
            .ToList();

        return new SnapshotExport(await SnapshotImportCsv.Write(rows), rows.Count);
    }
}
