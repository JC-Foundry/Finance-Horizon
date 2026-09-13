using Finance_Horizon.Services;
using Finance_Horizon.Services.Snapshots;

namespace Finance_Horizon.Extensions;

public static class ServiceRegistration
{
    public static IServiceCollection AddServices(this IServiceCollection services)
    {
        // The account URLs the navigation bar and the landing page both render.
        services.AddScoped<AccountLinkService>();
        
        services.AddScoped<AppSettingsService>();
        services.AddScoped<AccountsService>();
        services.AddScoped<RecurringPaymentService>();

        // Scoped like the services they depend on. What the record cache holds lives in IMemoryCache, so it
        // outlasts the request even though the class does not.
        services.AddScoped<SnapshotQueryService>();
        services.AddScoped<SnapshotRecordCache>();
        services.AddScoped<SnapshotRecordService>();
        services.AddScoped<SnapshotLedgerService>();

        // Sessions for filling in an earlier month have to outlive the request that starts them.
        services.AddSingleton<HistoricalSnapshotSessions>();

        return services;
    }
}