using CsvHelper;
using FH.Data.Enums;
using FH.Data.Helpers;
using FH.Data.Models;
using FH.Data.Models.Snapshots;
using Finance_Horizon.Models.Import;
using JC.Core.Models;
using JC.Core.Services.DataRepositories;
using JC.Web.UI.Helpers;
using Microsoft.AspNetCore.Http;

namespace Finance_Horizon.Services.Snapshots.Import;

/// <summary>
/// Reads a filled-in import file and records what is in it.
/// </summary>
/// <remarks>
/// Nothing here overwrites. A month already recorded against an account is passed over, so the same file can
/// be corrected and offered again without doubling anything up.
/// <para>
/// All or nothing: one line that cannot be used stops the whole file, and every problem is reported together
/// so the file can be put right in one pass. Partly importing would leave someone working out which lines
/// went in and which did not.
/// </para>
/// <para>
/// A line that is right but can never be recorded is a different thing from one that cannot be used. A closed
/// account, the open window onwards, and a month before an account opened are facts about the account and the
/// month rather than mistakes in the file, and a copy downloaded from Manage History holds all three. They are
/// passed over and counted, so a copy can be imported as it is.
/// </para>
/// </remarks>
public class SnapshotImportService
{
    /// <summary>The header row is the first, so the first line of data is the second.</summary>
    private const int FirstDataRow = 2;

    private readonly IRepositoryManager _repos;
    private readonly AccountsService _accounts;
    private readonly AppSettingsService _settings;
    private readonly SnapshotQueryService _snapshots;
    private readonly SnapshotRecordCache _recordCache;
    private readonly IUserInfo _userInfo;
    private readonly ILogger<SnapshotImportService> _logger;

    public SnapshotImportService(IRepositoryManager repos,
        AccountsService accounts,
        AppSettingsService settings,
        SnapshotQueryService snapshots,
        SnapshotRecordCache recordCache,
        IUserInfo userInfo,
        ILogger<SnapshotImportService> logger)
    {
        _repos = repos;
        _accounts = accounts;
        _settings = settings;
        _snapshots = snapshots;
        _recordCache = recordCache;
        _userInfo = userInfo;
        _logger = logger;
    }

    /// <summary>
    /// Records everything a file holds, or reports why it could not.
    /// </summary>
    /// <returns>
    /// What was recorded, or what stopped it. Null only where the file itself could not be taken at all,
    /// with the reason in model state.
    /// </returns>
    public async Task<SnapshotImportResult?> TryImport(IFormFile? file, ModelStateWrapper modelState)
    {
        if (!TryReadRows(file, modelState, out var rows))
            return null;

        // Closed accounts included, so a line for one is known to be the user's and passed over, rather than
        // refused as an account nobody has
        var accounts = (await _accounts.GetFinanceAccountEntitiesIncludingClosed())
            .ToDictionary(a => a.Id, StringComparer.Ordinal);

        var snapshotSettings = await _settings.GetSnapshotSettings();
        var openWindow = DateHelper.GetSnapshotPeriod(snapshotSettings);
        var recorded = await GetRecordedPeriods(rows);

        var errors = new List<SnapshotImportError>();
        var accountSnapshots = new List<AccountSnapshot>();
        var creditSnapshots = new List<CreditSnapshot>();
        var notes = new List<SnapshotNote>();
        var skipped = 0;
        var closedAccounts = 0;
        var fromOpenWindow = 0;
        var beforeOpened = 0;

        // Two lines for the same account and month would both pass every check on their own and then collide
        // on the key. Caught here rather than by the database.
        var seen = new HashSet<(ushort, ushort, string)>();

        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var rowNumber = i + FirstDataRow;

            // Nothing typed in: an answer, not a problem
            if (row.IsBlank)
            {
                skipped++;
                continue;
            }

            if (!TryReadRow(row, rowNumber, accounts, errors, out var account, out var period, out var value))
                continue;

            var key = (period.Year, period.Month, account.Id);

            // Before the lines that can never be recorded, so a copy imported back where it came from reads as
            // already recorded throughout
            if (recorded.Contains(key))
            {
                skipped++;
                continue;
            }

            // Closing an account means forgetting it. Anything still wanted for one is recorded by hand.
            if (account.IsDeleted)
            {
                closedAccounts++;
                continue;
            }

            // The open window and anything after it belong to Record Snapshot, whose cache would not hear about a
            // snapshot arriving through a file
            if (new DateTime(period.Year, period.Month, 1) >= openWindow)
            {
                fromOpenWindow++;
                continue;
            }

            // Every account left here is open, so only a date opened can rule a month out
            if (!AccountsService.IsAskedAbout(account, period.Year, period.Month, snapshotSettings))
            {
                beforeOpened++;
                continue;
            }

            if (!seen.Add(key))
            {
                errors.Add(new SnapshotImportError(rowNumber,
                    $"{account.Name} appears twice for {DateHelper.GetMonthDisplay(period.Month)} {period.Year}."));
                continue;
            }

            if (account.AccountType.IsCredit())
            {
                var snapshot = new CreditSnapshot(_userInfo.UserId)
                    { AccountId = account.Id, ClearingAmount = value };
                snapshot.SetDate(period.Year, period.Month);
                creditSnapshots.Add(snapshot);
            }
            else
            {
                var snapshot = new AccountSnapshot(_userInfo.UserId)
                    { AccountId = account.Id, Balance = value };
                snapshot.SetDate(period.Year, period.Month);
                accountSnapshots.Add(snapshot);
            }

            if (row.TryGetNote(out var note))
                notes.Add(new SnapshotNote(account.Id, period.Year, period.Month, note));
        }

        var passedOver = new SnapshotImportPassedOver(closedAccounts, fromOpenWindow, beforeOpened);

        if (errors.Count > 0)
            return new SnapshotImportResult(0, 0, skipped, passedOver, errors);

        var imported = accountSnapshots.Count + creditSnapshots.Count;
        if (imported == 0)
            return new SnapshotImportResult(0, 0, skipped, passedOver, errors);

        if (!await TrySave(accountSnapshots, creditSnapshots, notes))
        {
            modelState.AddModelError(string.Empty, "Your file could not be saved. Nothing was imported.");
            return null;
        }

        return new SnapshotImportResult(imported, notes.Count, skipped, passedOver, errors);
    }

    #region Private Methods

    private bool TryReadRows(IFormFile? file, ModelStateWrapper modelState, out List<SnapshotImport> rows)
    {
        rows = [];

        if (file is null || file.Length == 0)
        {
            modelState.AddModelError(nameof(file), "Choose a file to import.");
            return false;
        }

        // The name is checked and then forgotten: the file itself is never stored
        if (!Path.GetExtension(file.FileName)
                .Equals(SnapshotImportCsv.FileExtension, StringComparison.OrdinalIgnoreCase))
        {
            modelState.AddModelError(nameof(file), "That is not a CSV file. Import the file you downloaded, filled in.");
            return false;
        }

        try
        {
            using var reader = new StreamReader(file.OpenReadStream());
            using var csv = CsvReader.Create(reader, SnapshotImportCsv.Reading);

            rows = csv.GetRecords<SnapshotImport>().ToList();
        }
        catch (Exception ex)
        {
            // Malformed quoting, or something that is not a CSV wearing the extension
            _logger.LogWarning(ex, "Unable to read an import file.");
            modelState.AddModelError(nameof(file),
                "That file could not be read. Import the file you downloaded, filled in, saved as CSV.");
            return false;
        }

        if (rows.Count != 0)
            return true;

        modelState.AddModelError(nameof(file), "That file has nothing in it.");
        return false;
    }

    /// <summary>
    /// Whether a line is one that can be used at all: a real month, one of the user's accounts, and an amount.
    /// </summary>
    /// <remarks>
    /// Only what is wrong with the line itself. Whether its account and month can actually be recorded is settled
    /// by the caller, since those lines are passed over rather than stopping the file.
    /// </remarks>
    private static bool TryReadRow(SnapshotImport row,
        int rowNumber,
        IReadOnlyDictionary<string, FinanceAccount> accounts,
        List<SnapshotImportError> errors,
        out FinanceAccount account,
        out (ushort Year, ushort Month) period,
        out decimal value)
    {
        account = null!;
        period = default;
        value = 0;

        if (!row.TryGetYear(out var year) || !row.TryGetMonth(out var month)
                                          || year is < DateHelper.MinYear or > DateHelper.MaxYear
                                          || month is < DateHelper.MinMonth or > DateHelper.MaxMonth)
        {
            errors.Add(new SnapshotImportError(rowNumber, "The year or month is missing or not a real month."));
            return false;
        }

        if (!row.TryGetAccountId(out var accountId) || !accounts.TryGetValue(accountId, out account!))
        {
            errors.Add(new SnapshotImportError(rowNumber,
                $"{row.AccountName ?? "That account"} is not one of your accounts."));
            return false;
        }

        if (!row.TryGetValue(out value))
        {
            errors.Add(new SnapshotImportError(rowNumber, $"\"{row.Value}\" is not an amount."));
            return false;
        }

        period = (year, month);
        return true;
    }

    // Only the years the file actually mentions, so a file covering one month does not read a decade
    private async Task<HashSet<(ushort Year, ushort Month, string AccountId)>> GetRecordedPeriods(
        IReadOnlyList<SnapshotImport> rows)
    {
        var recorded = new HashSet<(ushort, ushort, string)>();

        var years = rows
            .Select(r => r.TryGetYear(out var year) ? year : (ushort)0)
            .Where(y => y is >= DateHelper.MinYear and <= DateHelper.MaxYear)
            .Distinct();

        foreach (var year in years)
        {
            foreach (var snapshot in await _snapshots.GetSnapshotsForPeriod<AccountSnapshot>(year, true, false, null))
                recorded.Add((snapshot.SnapshotYear, snapshot.SnapshotMonth, snapshot.AccountId));

            foreach (var snapshot in await _snapshots.GetSnapshotsForPeriod<CreditSnapshot>(year, true, false, null))
                recorded.Add((snapshot.SnapshotYear, snapshot.SnapshotMonth, snapshot.AccountId));
        }

        return recorded;
    }

    private async Task<bool> TrySave(IReadOnlyList<AccountSnapshot> accountSnapshots,
        IReadOnlyList<CreditSnapshot> creditSnapshots,
        IReadOnlyList<SnapshotNote> notes)
    {
        await _repos.BeginTransactionAsync();
        try
        {
            if (accountSnapshots.Count != 0)
                await _repos.GetRepository<AccountSnapshot>().AddRangeAsync(accountSnapshots, saveNow: false);

            if (creditSnapshots.Count != 0)
                await _repos.GetRepository<CreditSnapshot>().AddRangeAsync(creditSnapshots, saveNow: false);

            if (notes.Count != 0)
                await _repos.GetRepository<SnapshotNote>().AddRangeAsync(notes, saveNow: false);

            await _repos.CommitTransactionAsync();
        }
        catch (Exception ex)
        {
            await _repos.RollbackTransactionAsync();
            _logger.LogError(ex, "Unable to import {SnapshotCount} snapshots and {NoteCount} notes.",
                accountSnapshots.Count + creditSnapshots.Count, notes.Count);
            return false;
        }

        // An imported month may be one the recorder still believes is waiting, or the other way about
        _recordCache.Invalidate();

        _logger.LogInformation("Imported {SnapshotCount} snapshots and {NoteCount} notes.",
            accountSnapshots.Count + creditSnapshots.Count, notes.Count);
        return true;
    }

    #endregion
}
