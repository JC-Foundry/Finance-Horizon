using JC.Core.Models;

namespace Finance_Horizon.Services.DueNotifier;

/// <summary>
/// The daily pass that sends snapshot reminders.
/// </summary>
/// <remarks>
/// Only the work, as the contract asks: scheduling, retries and error recovery belong to whatever is hosting
/// it. <see cref="IBackgroundJob"/> lives in JC.Core precisely so this needs no reference to the package that
/// runs it, which is what leaves the choice of runner open.
/// <para>
/// It must run once a day. The notifier decides whom to send to by matching today against each person's
/// snapshot day, so running it twice in a day would send twice.
/// </para>
/// </remarks>
public class SnapshotDueJob : IBackgroundJob
{
    private readonly SnapshotDueNotifier _notifier;

    public SnapshotDueJob(SnapshotDueNotifier notifier)
    {
        _notifier = notifier;
    }

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
        => await _notifier.CheckAndNotify(cancellationToken);
}
