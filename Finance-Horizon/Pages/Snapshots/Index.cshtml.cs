using Finance_Horizon.Models.ViewModels;
using Finance_Horizon.Services.Snapshots;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Finance_Horizon.Pages.Snapshots;

/// <summary>
/// Where a month stands: which accounts have a snapshot for it and which are still waiting. The way into the
/// recorder, and where the recorder returns once it runs out of accounts.
/// </summary>
/// <remarks>
/// The open window's month by default. With a session in the address it is the earlier month that session is
/// filling in, and the session is passed on to the recorder.
/// </remarks>
public class IndexModel : PageModel
{
    private readonly SnapshotRecordService _recorder;

    public IndexModel(SnapshotRecordService recorder)
    {
        _recorder = recorder;
    }

    /// <summary>The month being shown. Null only when a session was asked for and has ended.</summary>
    public SnapshotRun? Run { get; private set; }

    /// <summary>The session from the address, carried on to the recorder.</summary>
    public string? Session { get; private set; }

    /// <summary>Every account for the month in list order, and whether it has a snapshot for it.</summary>
    public IReadOnlyList<(AccountViewModel Account, bool IsRecorded)> Accounts { get; private set; } = [];

    [TempData]
    public string? StatusMessage { get; set; }

    public async Task OnGetAsync(string? session)
    {
        Session = session;
        Run = await _recorder.GetRun(session);

        Accounts = Run?.Entries
            .Select(e => (new AccountViewModel(e.Account), !e.IsSnapshotRequired))
            .ToList() ?? [];
    }
}
