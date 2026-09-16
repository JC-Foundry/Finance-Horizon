using CsvHelper;
using FH.Data.Helpers;
using FH.Data.Models;
using FH.Data.Models.Snapshots;
using Finance_Horizon.Models.Import;
using JC.Web.UI.Helpers;

namespace Finance_Horizon.Services.Snapshots.Import;

/// <summary>
/// Builds the file someone fills in to import history.
/// </summary>
/// <remarks>
/// Everything but the figure and the note is filled in already, so the work is choosing which lines to offer
/// at all: the months that can still be imported, and within them the accounts that have nothing recorded.
/// </remarks>
public class SnapshotImportGeneration
{
    private readonly AccountsService _accounts;
    private readonly AppSettingsService _settings;
    private readonly SnapshotQueryService _snapshots;

    public SnapshotImportGeneration(AccountsService accounts,
        AppSettingsService settings,
        SnapshotQueryService snapshots)
    {
        _accounts = accounts;
        _settings = settings;
        _snapshots = snapshots;
    }

    /// <summary>
    /// Builds a file covering a range of months, or explains why it cannot.
    /// </summary>
    /// <remarks>
    /// Closed accounts are left out. Closing an account means forgetting it, and anything still wanted for
    /// one is recorded by hand rather than imported.
    /// <para>
    /// A month already recorded against an account is left out too, since an import never overwrites what is
    /// there. Offering a line that would be discarded only invites someone to fill it in for nothing.
    /// </para>
    /// </remarks>
    public async Task<SnapshotImportTemplate?> TryGenerateImportFile(ushort yearFrom, ushort monthFrom,
        ushort yearTo, ushort monthTo, ModelStateWrapper modelState)
    {
        (yearFrom, monthFrom) = DateHelper.Clamp(yearFrom, monthFrom);
        (yearTo, monthTo) = DateHelper.Clamp(yearTo, monthTo);

        var from = new DateTime(yearFrom, monthFrom, 1);
        var to = new DateTime(yearTo, monthTo, 1);

        if (from > to)
        {
            modelState.AddModelError(nameof(yearFrom), "The first month must come before the last.");
            return null;
        }

        // The open window and anything after it belong to Record Snapshot, whose cache would not hear about
        // a snapshot arriving through a file
        var snapshotSettings = await _settings.GetSnapshotSettings();
        var openWindow = DateHelper.GetSnapshotPeriod(snapshotSettings);
        var latest = openWindow.AddMonths(-1);

        if (from > latest)
        {
            modelState.AddModelError(nameof(yearFrom),
                $"Choose a month before {openWindow:MMMM yyyy}. That month is recorded from Record Snapshot.");
            return null;
        }

        // Quietly pulled back rather than refused: the range covered comes back with the file, so what it
        // ended up being can be said plainly
        if (to > latest)
            to = latest;

        var accounts = await _accounts.GetFinanceAccountEntities();
        if (accounts.Count == 0)
            return new SnapshotImportTemplate(string.Empty, 0, from, to);

        var recorded = await GetRecordedPeriods(from, to);

        var rows = new List<SnapshotImport>();
        for (var period = from; period <= to; period = period.AddMonths(1))
        {
            var year = (ushort)period.Year;
            var month = (ushort)period.Month;

            // A month before an account opened is left out for the same reason an already-recorded one is: the
            // importer would refuse the line, so offering it invites someone to fill it in for nothing
            rows.AddRange(accounts
                .Where(a => AccountsService.IsAskedAbout(a, year, month, snapshotSettings)
                            && !recorded.Contains((year, month, a.Id)))
                .Select(a => new SnapshotImport(year, month, a)));
        }

        return new SnapshotImportTemplate(await WriteCsv(rows), rows.Count, from, to);
    }

    // Whole years rather than month by month: the query service reads a year at a time, and a range of a few
    // years is a handful of round trips against a walk of one per month.
    private async Task<HashSet<(ushort Year, ushort Month, string AccountId)>> GetRecordedPeriods(
        DateTime from, DateTime to)
    {
        var recorded = new HashSet<(ushort, ushort, string)>();

        for (var year = (ushort)from.Year; year <= to.Year; year++)
        {
            foreach (var snapshot in await _snapshots.GetSnapshotsForPeriod<AccountSnapshot>(year, true, false, null))
                recorded.Add((snapshot.SnapshotYear, snapshot.SnapshotMonth, snapshot.AccountId));

            foreach (var snapshot in await _snapshots.GetSnapshotsForPeriod<CreditSnapshot>(year, true, false, null))
                recorded.Add((snapshot.SnapshotYear, snapshot.SnapshotMonth, snapshot.AccountId));
        }

        return recorded;
    }

    // The writer is closed before the text is read, because that is what flushes it
    private static async Task<string> WriteCsv(IReadOnlyList<SnapshotImport> rows)
    {
        var writer = new StringWriter();

        await using (var csv = new CsvWriter(writer, SnapshotImportCsv.Writing))
            await csv.WriteRecordsAsync(rows);

        return writer.ToString();
    }
}
