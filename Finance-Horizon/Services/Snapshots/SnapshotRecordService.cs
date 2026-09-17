using FH.Data.Enums;
using FH.Data.Helpers;
using FH.Data.Models;
using FH.Data.Models.Snapshots;
using Finance_Horizon.Models;
using JC.Core.Models;
using JC.Core.Services.DataRepositories;
using JC.Web.UI.Helpers;

namespace Finance_Horizon.Services.Snapshots;

public class SnapshotRecordService
{
    private readonly IRepositoryManager _repos;
    private readonly SnapshotRecordCache _recordCache;
    private readonly SnapshotQueryService _snapshots;
    private readonly AppSettingsService _settings;
    private readonly AccountsService _accounts;
    private readonly HistoricalSnapshotSessions _sessions;
    private readonly IUserInfo _userInfo;
    private readonly ILogger<SnapshotRecordService> _logger;

    public SnapshotRecordService(IRepositoryManager repos,
        SnapshotRecordCache recordCache,
        SnapshotQueryService snapshots,
        AppSettingsService settings,
        AccountsService accounts,
        HistoricalSnapshotSessions sessions,
        IUserInfo userInfo,
        ILogger<SnapshotRecordService> logger)
    {
        _repos = repos;
        _recordCache = recordCache;
        _snapshots = snapshots;
        _settings = settings;
        _accounts = accounts;
        _sessions = sessions;
        _userInfo = userInfo;
        _logger = logger;
    }

    #region Runs

    /// <summary>
    /// The run a snapshot page is working through: the open window when no session is given, otherwise the
    /// earlier month behind the session.
    /// </summary>
    /// <returns>
    /// Null only for a session that is unknown, has expired, belongs to someone else, or whose month is no longer
    /// before the open window.
    /// </returns>
    public async Task<SnapshotRun?> GetRun(string? sessionKey)
        => string.IsNullOrWhiteSpace(sessionKey)
            ? await GetCurrentRun()
            : await GetHistoricalRun(sessionKey);

    /// <summary>
    /// What the snapshot prompt asks for: the open window, while any of its accounts still needs a snapshot. Null where
    /// there is nothing to ask for, because every account is recorded or there are no accounts to record.
    /// </summary>
    /// <remarks>
    /// Read on every application page, so it goes no further than the open window's cached entries and the settings.
    /// </remarks>
    public async Task<SnapshotPrompt?> GetPrompt()
    {
        var settings = await _settings.GetSnapshotSettings();
        var run = await GetCurrentRun(settings);

        if (!run.HasAccounts || run.IsComplete)
            return null;

        // The window closes as the next snapshot day begins, so the day before is the last it can be recorded on
        return new SnapshotPrompt(run.Period, run.RecordedCount, run.Entries.Count,
            DateHelper.GetNextWindowOpening(settings).AddDays(-1));
    }

    /// <summary>
    /// Starts filling in an earlier month.
    /// </summary>
    /// <returns>The session key the snapshot pages carry, or null with the reason added to model state.</returns>
    public async Task<string?> TryStartHistoricalRun(ushort year, ushort month, ModelStateWrapper modelState)
    {
        if (month is < 1 or > 12)
        {
            modelState.AddModelError("Month", "Choose a month.");
            return null;
        }

        //The earliest year SnapshotBase accepts
        if (year < DateHelper.MinYear)
        {
            modelState.AddModelError("Month", $"Choose a month from January {DateHelper.MinYear} onwards.");
            return null;
        }

        //The open window and anything after it belong to the everyday recorder, whose cache would not hear about
        //a snapshot recorded through a session
        var openWindow = DateHelper.GetSnapshotPeriod(await _settings.GetSnapshotSettings());
        if (new DateTime(year, month, 1) >= openWindow)
        {
            modelState.AddModelError("Month",
                $"Choose a month before {openWindow:MMMM yyyy}. That month is recorded from Record Snapshot.");
            return null;
        }

        return _sessions.Start(_userInfo.UserId, year, month);
    }

    #region Private Methods

    private async Task<SnapshotRun> GetCurrentRun()
        => await GetCurrentRun(await _settings.GetSnapshotSettings());

    private async Task<SnapshotRun> GetCurrentRun(SnapshotSettings settings)
        => new(DateHelper.GetSnapshotPeriod(settings), await _recordCache.GetSnapshotRecords(), null);

    //Worked out afresh on every use rather than cached, so accounts added or closed and snapshots recorded
    //elsewhere all show straight away. Only used while filling in the past, so the everyday recorder never pays for it.
    private async Task<SnapshotRun?> GetHistoricalRun(string sessionKey)
    {
        if (!_sessions.TryGet(sessionKey, _userInfo.UserId, out var session))
            return null;

        var snapshotSettings = await _settings.GetSnapshotSettings();

        //A preference change can move the open window back onto this month, which is then the everyday
        //recorder's to fill in
        var period = new DateTime(session.Year, session.Month, 1);
        if (period >= DateHelper.GetSnapshotPeriod(snapshotSettings))
            return null;

        //Closed accounts are still asked about for the months that were being requested before they closed
        var accounts =
            await _accounts.GetFinanceAccountEntitiesOpenDuring(session.Year, session.Month, snapshotSettings);
        var accountIds = accounts.Where(a => a.AccountType.IsAccount()).Select(a => a.Id).ToList();
        var creditIds = accounts.Where(a => a.AccountType.IsCredit()).Select(a => a.Id).ToList();

        //Each id is only ever looked up in its own type's table, so one set covers both
        var recordedIds = (await _snapshots.GetSnapshotsForPeriod<AccountSnapshot>(session.Year, session.Month, true, false, accountIds))
            .Select(s => s.AccountId)
            .Concat((await _snapshots.GetSnapshotsForPeriod<CreditSnapshot>(session.Year, session.Month, true, false, creditIds))
                .Select(s => s.AccountId))
            .ToHashSet();

        var entries = accounts
            .Select(a => new SnapshotRecordEntry(a, !recordedIds.Contains(a.Id)))
            .ToList();

        return new SnapshotRun(period, entries, sessionKey);
    }

    #endregion

    #endregion

    #region Recording Snapshots

    /// <summary>
    /// Records a snapshot for an account still waiting in a run: the earlier month behind the session, or the
    /// open window when there is no session.
    /// </summary>
    /// <remarks>
    /// The run is resolved here rather than taken from the caller, so only an account the run is still waiting on
    /// can be recorded, and only for the run's month. Anything else is refused, including a second submit for an
    /// account already saved.
    /// </remarks>
    public async Task<bool> TryRecordSnapshot(string? sessionKey, string accountId, decimal value, string? note = null)
    {
        //A blank id would match the first account waiting rather than the one on screen
        if (string.IsNullOrWhiteSpace(accountId))
            return false;

        var run = await GetRun(sessionKey);
        var account = run?.FindRequired(accountId);
        if (run == null || account == null)
            return false;

        var key = SnapshotKey.All(account.Id, (ushort)run.Period.Year, (ushort)run.Period.Month);
        if (!await TryRecordSnapshot(account, key, value, note))
            return false;

        //Only the open window keeps its statuses in the record cache. An earlier month's are read afresh each time.
        if (!run.IsHistorical && !await _recordCache.TryUpdateEntry(account.Id))
            _logger.LogWarning("Unable to update recorded entries cache entry for account {AccountId}. " +
                               "Next snapshot recorded may fail", account.Id);

        return true;
    }

    #region Private Methods

    private async Task<bool> TryRecordSnapshot(FinanceAccount account, SnapshotKey key, decimal value, string? note)
        => account.AccountType.IsCredit()
            ? await TryRecordCreditSnapshot(key, value, note)
            : await TryRecordAccountSnapshot(key, value, note);

    private async Task<bool> TryRecordAccountSnapshot(SnapshotKey key, decimal value, string? note)
    {
        //SnapshotKey values cannot be null here, we set them in calling method
        //This is defensive check, throwing is appropriate here
        if(key.AccountId == null || key.Year == null || key.Month == null)
            throw new InvalidOperationException("SnapshotKey values cannot be null here.");

        var accountSnapshot = new AccountSnapshot(_userInfo.UserId)
        {
            AccountId = key.AccountId,
            Balance = value
        };
        accountSnapshot.SetDate((ushort)key.Year, (ushort)key.Month);
        return await TryRecordSnapshot(accountSnapshot, note);
    }

    private async Task<bool> TryRecordCreditSnapshot(SnapshotKey key, decimal value, string? note)
    {
        //SnapshotKey values cannot be null here, we set them in calling method
        //This is defensive check, throwing is appropriate here
        if(key.AccountId == null || key.Year == null || key.Month == null)
            throw new InvalidOperationException("SnapshotKey values cannot be null here.");

        var creditSnapshot = new CreditSnapshot(_userInfo.UserId)
        {
            AccountId = key.AccountId,
            ClearingAmount = value
        };
        creditSnapshot.SetDate((ushort)key.Year, (ushort)key.Month);
        return await TryRecordSnapshot(creditSnapshot, note);
    }

    private async Task<bool> TryRecordSnapshot<T>(T snapshot, string? noteText)
        where T : SnapshotBase
    {
        SnapshotNote? note = null;
        if(!string.IsNullOrWhiteSpace(noteText))
            note = new SnapshotNote(snapshot.AccountId, snapshot.SnapshotYear, snapshot.SnapshotMonth, noteText);

        await _repos.BeginTransactionAsync();
        try
        {
            await _repos.GetRepository<T>()
                .AddAsync(snapshot, saveNow: false);

            if(note != null)
                await _repos.GetRepository<SnapshotNote>()
                    .AddAsync(note, saveNow: false);

            //Nothing reaches the database until this: both adds above are deferred
            await _repos.CommitTransactionAsync();

            _logger.LogInformation("Successfully recorded snapshot for year {Year} and month {Month}, on account {AccountId}"
                + (note != null ? ", with note {NoteId}." : "."),
                snapshot.SnapshotYear, snapshot.SnapshotMonth, snapshot.AccountId, note?.Id);
            return true;
        }
        catch (Exception ex)
        {
            await _repos.RollbackTransactionAsync();
            _logger.LogError(ex, "Unable to record snapshot for year {Year} and month {Month}, on account {AccountId}.",
                snapshot.SnapshotYear, snapshot.SnapshotMonth, snapshot.AccountId);
            return false;
        }
    }

    #endregion

    #endregion
}
