using Finance_Horizon.Services;

namespace Finance_Horizon.Extensions;

public static class ServiceRegistration
{
    public static IServiceCollection AddServices(this IServiceCollection services)
    {
        services.AddScoped<RecurringPaymentService>();
        
        return services;
    }
}