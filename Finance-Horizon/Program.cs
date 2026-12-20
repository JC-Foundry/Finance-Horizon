using System.Globalization;
using Finance_Horizon.Authentication;
using Finance_Horizon.Services.DueNotifier;
using Hangfire;
using Hangfire.Dashboard;
using JC.BackgroundJobs.Extensions;
using JC.SqlServer.Hangfire;
using Finance_Horizon.Extensions;
using Finance_Horizon.Services;
using JC.CAP.Extensions;
using JC.Communication.Email.Services;
using JC.Core.Services;
using Microsoft.AspNetCore.Authorization;

// Default application culture
var culture = CultureInfo.GetCultureInfo("en-GB");

CultureInfo.DefaultThreadCurrentCulture = culture;
CultureInfo.DefaultThreadCurrentUICulture = culture;

var builder = WebApplication.CreateBuilder(args);

if (Directory.Exists("/run/secrets"))
    builder.Configuration.AddKeyPerFile("/run/secrets", optional: false);

// Syncfusion licence — before anything can touch a Syncfusion component.
Syncfusion.Licensing.SyncfusionLicenseProvider.RegisterLicense(
    builder.Configuration["SYNCFUSION_KEY"]);

builder.Services.AddJCPackages(builder.Configuration, builder.Environment.IsDevelopment());

builder.Services.AddRazorPages();

// Generated URLs are lowercase. This only changes how links are written — matching is already
// case-insensitive — so it cannot break an address someone has bookmarked.
// Query strings are deliberately left alone: their values carry ids and return URLs that are
// case-sensitive, and lowercasing those would corrupt them.
// Lowercasing cannot introduce a word break, so a multi-word page declares its own hyphenated
// route beside @page rather than being served as one run-on word.
builder.Services.AddRouting(options => options.LowercaseUrls = true);

builder.Services.AddServices();

// Authenticated by default. A fallback policy applies only where an endpoint carries no
// authorisation metadata of its own, so [AllowAnonymous] is the escape hatch — including on
// the CAP endpoints, every one of which declares it and so stays reachable for sign-in.
builder.Services.AddAuthorization(options =>
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build());

// Hangfire rather than the hosted-service runner, so a run survives a restart and can be seen and
// retried. Its own store, which need not be the application's: Financial Horizon is on MySQL and
// Hangfire is on SQL Server, read from ConnectionStrings:HangfireConnection.
builder.Services.AddHangfireSqlServer(builder.Configuration);

// Once a day. The notifier picks out whose snapshot day is today, so a second run in the same day
// would send the same reminders again.
builder.Services.AddHangfireJob<SnapshotDueJob>(options =>
{
    options.Cron = "0 8 * * *";
    options.JobId = nameof(SnapshotDueJob);

    // Cron in the application's own time zone, since a snapshot day is a calendar day where the
    // person is. UTC would send an hour early through British Summer Time.
    options.TimeZone = TimeZoneInfo.Local;
});

// Housekeeping, overnight and half an hour apart so the two never compete for the database. Each clears records older
// than the retention period set in PackageRegistration.
builder.Services.AddHangfireJob<AuditCleanupJob>(options =>
{
    options.Cron = "0 3 * * *";
    options.JobId = nameof(AuditCleanupJob);
    options.TimeZone = TimeZoneInfo.Local;
});

builder.Services.AddHangfireJob<EmailLogCleanupJob>(options =>
{
    options.Cron = "30 3 * * *";
    options.JobId = nameof(EmailLogCleanupJob);
    options.TimeZone = TimeZoneInfo.Local;
});

var app = builder.Build();

await app.UseJCPackages();

// Outside the Razor Pages pipeline, so the fallback policy above never reaches it. Left to itself it
// allows local requests only, which stops meaning anything once something else terminates TLS in
// front of it, so the filter is what actually guards it.
app.UseHangfireDashboard("/jobs", new DashboardOptions
{
    DashboardTitle = "Financial Horizon — Background Jobs",
    Authorization = [new JobDashboardAuthorisation()]
});

// Publishes the role catalogue to CAP once. Left at throwOnFail: true so a wrong
// secret or an unreachable CAP stops startup rather than surfacing at the first
// sign-in — an application that starts has proved it can reach CAP as itself.
await app.SyncCapRolesAsync<AppRoles>(false);

app.MapRazorPages();

app.Run();
