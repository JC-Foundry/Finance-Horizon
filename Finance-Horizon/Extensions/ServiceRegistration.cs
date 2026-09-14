using Finance_Horizon.Abstractions;
using Finance_Horizon.Services;
using Finance_Horizon.Services.DueNotifier;
using Finance_Horizon.Services.Reports;
using Finance_Horizon.Services.Reports.Builders;
using Finance_Horizon.Services.Snapshots;
using Finance_Horizon.Services.Snapshots.Import;

namespace Finance_Horizon.Extensions;

public static class ServiceRegistration
{
    public static IServiceCollection AddServices(this IServiceCollection services)
    {
        // The account URLs the navigation bar and the landing page both render.
        services.AddScoped<AccountLinkService>();
        
        services.AddScoped<AppSettingsService>();

        // Snapshot reminders: the notifier does the work, the job is what a runner schedules.
        services.AddScoped<SnapshotDueNotifier>();
        services.AddScoped<SnapshotDueJob>();
        services.AddScoped<AccountsService>();
        services.AddScoped<RecurringPaymentService>();

        // Scoped like the services they depend on. What the record cache holds lives in IMemoryCache, so it
        // outlasts the request even though the class does not.
        services.AddScoped<SnapshotQueryService>();
        services.AddScoped<SnapshotRecordCache>();
        services.AddScoped<SnapshotRecordService>();
        services.AddScoped<SnapshotLedgerService>();

        // Building the file someone fills in, and reading it back
        services.AddScoped<SnapshotImportGeneration>();
        services.AddScoped<SnapshotImportService>();

        // What reports are built from. Scoped like the record cache, for the same reason.
        services.AddScoped<PositionsCache>();
        services.AddScoped<CommitmentsCache>();

        // Every report registers a builder, and the registered builders are the catalogue.
        services.AddScoped<IReportBuilder, AccountValueReport>();
        services.AddScoped<IReportBuilder, AccountComparisonReport>();
        services.AddScoped<IReportBuilder, RollingAverageReport>();
        services.AddScoped<IReportBuilder, MovementReport>();
        services.AddScoped<IReportBuilder, YearOnYearReport>();
        services.AddScoped<IReportBuilder, UnusualMovementsReport>();
        services.AddScoped<IReportBuilder, RecurringPaymentCostReport>();
        services.AddScoped<IReportBuilder, RecurringPaymentBreakdownReport>();
        services.AddScoped<ReportService>();

        // The Dashboard's verdict, which is not in the report catalogue
        services.AddScoped<VerdictService>();

        // Sessions for filling in an earlier month have to outlive the request that starts them.
        services.AddSingleton<HistoricalSnapshotSessions>();

        return services;
    }
}
