using Finance_Horizon.Services;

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
        
        return services;
    }
}