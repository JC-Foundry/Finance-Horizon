using FH.Data;
using JC.CAP.Extensions;
using JC.Communication.Email.Models;
using JC.Communication.Email.Models.Options;
using JC.Communication.Extensions;
using JC.Core.Extensions;
using JC.MySql;
using JC.Web.Extensions;

namespace Finance_Horizon.Extensions;

public static class PackageRegistration
{
    public static IServiceCollection AddJCPackages(this IServiceCollection services, IConfiguration config, bool isDevelopment)
    {
        services.AddCore<FinanceHorizonDbContext>();

        services.AddMySqlDatabase(config, migrationsAssembly: "Finance-Horizon");
        
        services.AddCap(opt =>
        {
            //TODO: Configure JC.CAP
        });

        services.AddEmail(config, opt =>
        {
            opt.LoggingMode = isDevelopment
                ? EmailLoggingMode.FullLog
                : EmailLoggingMode.ExcludeContent;
            opt.Provider = isDevelopment
                ? EmailProvider.Console
                : EmailProvider.Microsoft;
        });

        //TODO - Properly configure web defaults
        services.AddWebDefaults(
            configureClientIp: ipOpt =>
            {
                //Can trust due to deployment configuration
                ipOpt.TrustProxyHeaders = true;
            }, 
            useEncryptedCookies: true);
        
        return services;
    }
}