using Finance_Horizon.Abstractions;
using Finance_Horizon.Services;
using Finance_Horizon.Services.Dashboard;
using Finance_Horizon.Services.DueNotifier;
using Finance_Horizon.Services.Reports;
using Finance_Horizon.Services.Reports.Builders;
using Finance_Horizon.Services.Snapshots;
using Finance_Horizon.Services.Snapshots.Import;
using Finance_Horizon.Services.Verdicts;
using Finance_Horizon.Services.Verdicts.Questions;
using Finance_Horizon.Services.Verdicts.Signals;

namespace Finance_Horizon.Extensions;

public static class ServiceRegistration
{
    public static IServiceCollection AddServices(this IServiceCollection services)
    {
        // The account URLs the navigation bar and the landing page both render.
        services.AddScoped<AccountLinkService>();
        
        services.AddScoped<AppSettingsService>();

        // The privacy policy and terms of service, read from the static file root
        services.AddScoped<PolicyDocumentService>();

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

        // Building the file someone fills in, reading it back, and copying out what is recorded in the same layout
        services.AddScoped<SnapshotImportGeneration>();
        services.AddScoped<SnapshotImportService>();
        services.AddScoped<SnapshotExportService>();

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
        services.AddScoped<IReportBuilder, ProjectionReport>();
        services.AddScoped<ReportService>();

        // The Dashboard's verdict, which is not in the report catalogue
        services.AddScoped<TrendService>();

        // The Dashboard itself: what can be a panel, the layout as drawn, and changing it
        services.AddScoped<PanelCatalogue>();
        services.AddScoped<DashboardService>();
        services.AddScoped<DashboardLayoutService>();
        services.AddScoped<DashboardCustomiseService>();

        // Every signal measures one thing about the data for any question to draw on, and the registered signals are the
        // catalogue, as the report builders are
        services.AddScoped<ISignal, PeriodComparisonSignal>();
        services.AddScoped<ISignal, SameMonthsLastYearSignal>();
        services.AddScoped<ISignal, DirectionSignal>();
        services.AddScoped<ISignal, SmoothedDirectionSignal>();
        services.AddScoped<ISignal, MonthlyMovementSignal>();
        services.AddScoped<ISignal, CommitmentCostSignal>();
        services.AddScoped<ISignal, ProjectedDirectionSignal>();
        services.AddScoped<ISignal, SteadinessSignal>();
        services.AddScoped<ISignal, UnusualMonthsSignal>();

        // The long run: whether the years creep one way, and where the figure stepped to a level it then kept. Neither
        // is measured until a question names it.
        services.AddScoped<ISignal, LongTermDriftSignal>();
        services.AddScoped<ISignal, SharpChangeSignal>();

        // The first signal reading where a figure stands rather than which way it is heading
        services.AddScoped<ISignal, OverdrawnSignal>();

        // Every question answers from the request's findings, each signal measured at most once, and the registered
        // questions are the question catalogue
        services.AddScoped<SignalFindings>();
        services.AddScoped<IVerdictQuestion, WealthAccumulatingQuestion>();
        services.AddScoped<IVerdictQuestion, SavingsGrowingQuestion>();
        services.AddScoped<IVerdictQuestion, CreditRelianceQuestion>();
        services.AddScoped<IVerdictQuestion, CreditUnderControlQuestion>();
        services.AddScoped<IVerdictQuestion, MoreStableQuestion>();
        services.AddScoped<IVerdictQuestion, ImprovedRecentlyQuestion>();
        services.AddScoped<IVerdictQuestion, BetterThanLastYearQuestion>();
        services.AddScoped<IVerdictQuestion, TrendOrBlipQuestion>();
        services.AddScoped<IVerdictQuestion, MomentumQuestion>();
        services.AddScoped<IVerdictQuestion, SustainableQuestion>();
        services.AddScoped<IVerdictQuestion, CommitmentsProblemQuestion>();
        services.AddScoped<IVerdictQuestion, CommitmentsAffectingProgressQuestion>();
        services.AddScoped<IVerdictQuestion, RecoveringFromSetbackQuestion>();
        services.AddScoped<IVerdictQuestion, OnCourseToImproveQuestion>();
        services.AddScoped<IVerdictQuestion, PictureChangingQuestion>();

        // One reading of each type, which is what the trend tiles state: the direction over the last few months, the
        // long run across five years, and whether the level held. Types are never mixed, so each is its own question.
        services.AddScoped<IVerdictQuestion, CurrentAccountsDirectionQuestion>();
        services.AddScoped<IVerdictQuestion, SavingsTrajectoryQuestion>();
        services.AddScoped<IVerdictQuestion, CurrentAccountsTrajectoryQuestion>();
        services.AddScoped<IVerdictQuestion, CardsTrajectoryQuestion>();
        services.AddScoped<IVerdictQuestion, SavingsSettledQuestion>();
        services.AddScoped<IVerdictQuestion, CurrentAccountsSettledQuestion>();
        services.AddScoped<IVerdictQuestion, CardsSettledQuestion>();

        // Where current accounts stand, rather than which way they are heading
        services.AddScoped<IVerdictQuestion, ConsistentlyOverdrawnQuestion>();

        services.AddScoped<VerdictService>();

        // Sessions for filling in an earlier month have to outlive the request that starts them.
        services.AddSingleton<HistoricalSnapshotSessions>();

        return services;
    }
}
