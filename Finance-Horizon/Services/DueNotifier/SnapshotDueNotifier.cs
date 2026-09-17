using FH.Data.Helpers;
using FH.Data.Models;
using Finance_Horizon.Extensions;
using Finance_Horizon.Helpers;
using JC.CAP.Models;
using JC.CAP.Services;
using JC.Communication.Email.Helpers;
using JC.Communication.Email.Models;
using JC.Communication.Email.Services;
using JC.Identity.Shared.Extensions;

namespace Finance_Horizon.Services.DueNotifier;

/// <summary>
/// Tells people their snapshot is due, on the day it becomes due.
/// </summary>
/// <remarks>
/// Email only. Inside the application a snapshot being due is shown live from the open window, so a stored
/// notification would only be a second and staler copy of the same message.
/// <para>
/// Works member by member rather than sweeping the settings table, which is the pattern the suite intends
/// for a job acting on behalf of users: CAP holds the members, and a scope is opened as each one so the
/// ordinary services behave exactly as they do in a request. Nothing here opts out of the ownership filter.
/// </para>
/// </remarks>
public class SnapshotDueNotifier
{
    /// <summary>The brand the email wears, rather than whatever the host happens to be called.</summary>
    private static readonly EmailBranding Branding = new("Financial Horizon")
    {
        BrandStart = "#0f766e",
        BrandEnd = "#14b8a6",
        HeaderCaption = "#d9f2ee"
    };

    private readonly IServiceProvider _services;
    private readonly CapUserCache _members;
    private readonly IConfiguration _config;
    private readonly LinkGenerator _links;
    private readonly ILogger<SnapshotDueNotifier> _logger;

    public SnapshotDueNotifier(IServiceProvider services,
        CapUserCache members,
        IConfiguration config,
        LinkGenerator links,
        ILogger<SnapshotDueNotifier> logger)
    {
        _services = services;
        _members = members;
        _config = config;
        _links = links;
        _logger = logger;
    }

    /// <summary>
    /// Sends today's reminders, and returns how many went out.
    /// </summary>
    /// <remarks>
    /// Every live member is considered, and those whose snapshot day is today are written to. That day
    /// falling once a month is what makes a daily run send exactly once per person with nothing having to
    /// remember that it did. The day is clamped to the month's length first, so a preference of the 31st is
    /// reached on the 30th in November and the 28th in February.
    /// <para>
    /// A run missed altogether is a month missed for the people it would have reached: nothing catches up
    /// afterwards. That is the price of keeping no record of who has been told, and is worth revisiting if
    /// the schedule ever proves unreliable.
    /// </para>
    /// </remarks>
    public async Task<int> CheckAndNotify(CancellationToken cancellationToken = default)
    {
        // Local: a snapshot day is a day where the person is, not where the server is
        var today = DateTime.Now;

        var members = await _members.GetUsersAsync(cancellationToken);
        if (members.Count == 0)
        {
            _logger.LogInformation("No members to remind.");
            return 0;
        }

        // The same for everyone, so worked out once. Missing, the reminders still go, without the button.
        var recordUrl = RecordSnapshotUrl();
        if (recordUrl is null)
            _logger.LogWarning("Snapshot reminders will have no button: {Key} is not configured as an absolute address.",
                AppConfigurationExtensions.ApplicationUrlKey);

        var sent = 0;
        foreach (var member in members)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // One failure must not cost everyone behind it their reminder
            try
            {
                if (await TrySend(member, today, recordUrl, cancellationToken))
                    sent++;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unable to send a snapshot reminder to {UserId}.", member.Id);
            }
        }

        _logger.LogInformation("Sent {SentCount} snapshot reminders across {MemberCount} members.",
            sent, members.Count);
        return sent;
    }

    #region Private Methods

    /// <summary>
    /// Where the email's button leads: Record Snapshot, at the application's configured address. Null where no absolute
    /// address is configured.
    /// </summary>
    /// <remarks>
    /// From configuration rather than a request, since the job runs with no request to take an address from. The path is
    /// generated rather than written out, so it follows the page's own route and the lowercase addresses. Someone not
    /// signed in is taken to sign in and brought straight back.
    /// </remarks>
    private string? RecordSnapshotUrl()
    {
        var root = _config.ApplicationUrl();
        if (root is null || !Uri.TryCreate(root, UriKind.Absolute, out _))
            return null;

        return _links.GetPathByPage(NavHelper.SnapshotsIndexPage) is { } path
            ? $"{root.TrimEnd('/')}{path}"
            : null;
    }

    private async Task<bool> TrySend(CapUser member, DateTime today, string? recordUrl,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(member.Email))
        {
            _logger.LogWarning("Skipped a snapshot reminder for {UserId}: no email address held.", member.Id);
            return false;
        }

        // Stands the member up as the current user for everything resolved inside, so the ownership filter,
        // IUserInfo and the audit stamp all behave as they would in that person's own request
        await using var scope = _services.CreateAsyncScopeForUser(member, member.Roles);
        var appSettings = scope.ServiceProvider.GetRequiredService<AppSettingsService>();

        // Read without creating: a member who has never opened the application is still reminded, on the
        // defaults, but the job does not leave a settings row behind for someone who has never been here
        var settings = await appSettings.FindAppSettings() ?? new ApplicationSettings(member.Id);

        if (!settings.EmailNotificationsEnabled)
            return false;

        if (DateHelper.GetSnapshotDay(settings.SnapshotDay, today.Year, today.Month) != today.Day)
            return false;

        var period = DateHelper.GetSnapshotPeriod(
            new SnapshotSettings(settings.SnapshotDay, settings.OffsetSnapshotMonth), today);

        var (html, plain) = BuildBody(period, member.DisplayName, settings.RecordAfterPayDay, recordUrl).Build();

        await scope.ServiceProvider.GetRequiredService<IEmailService>()
            .SendAsync([new EmailRecipient(member.Email!, member.DisplayName)],
                $"Your {period:MMMM} snapshot is due", plain, html);

        _logger.LogInformation("Sent a snapshot reminder to {UserId} for {Period}.",
            member.Id, period.ToString("MMMM yyyy"));
        return true;
    }

    // Built here rather than from a template, so the wording and the branding travel together
    private static EmailBodyBuilder BuildBody(DateTime period, string? displayName, bool recordAfterPayDay,
        string? recordUrl)
    {
        var builder = EmailBodyBuilder.Create(Branding, period.ToString("MMMM yyyy"));

        builder.Paragraph(string.IsNullOrWhiteSpace(displayName) ? "Hello," : $"Hello {displayName},");
        builder.Paragraph($"It is time to record where your accounts stand for {period:MMMM yyyy}.");

        // Stated back every time, because the commonest way the figures degrade is forgetting months later
        // which convention was chosen rather than deliberately changing it
        builder.Paragraph(recordAfterPayDay
            ? "You record your figures after payday, so use the balances as they stand once you have been paid."
            : "You record your figures before payday, so use the balances as they stand before you are paid.");

        builder.Paragraph("It takes a minute, and it is the one thing everything else depends on.");

        // Last, so it is the thing to do once the reminder has been read. The builder writes the address beneath the
        // button as well, and as the whole link in the plain text version.
        if (recordUrl is not null)
            builder.Button($"Record your {period:MMMM} snapshot", recordUrl);

        return builder;
    }

    #endregion
}
