using FH.Data;
using JC.CAP.Extensions;
using JC.Communication.Email.Models;
using JC.Communication.Email.Models.Options;
using JC.Communication.Extensions;
using JC.Communication.Notifications.Models.Options;
using JC.Communication.Web.Extensions;
using JC.Core.Extensions;
using JC.MySql;
using JC.Web.Extensions;
using JC.Web.UI.Framework;

namespace Finance_Horizon.Extensions;

public static class PackageRegistration
{
    public static IServiceCollection AddJCPackages(this IServiceCollection services, IConfiguration config, bool isDevelopment)
    {
        services.AddCore<FinancialHorizonDbContext>();

        // Migrations live in FH.Data alongside the context, matching the convention in Portfolio.
        services.AddMySqlDatabase<FinancialHorizonDbContext>(config, migrationsAssembly: "FH.Data");
        
        // Binds CapOptions from the SSO section, registers the session cookie as the
        // default scheme, the OpenIddict client for CAP and the shared identity runtime.
        // Every default is taken: CAP's own policy governs two-factor, the session is
        // the 14 days CAP's refresh token allows, and a role refusal is a plain 403.
        services.AddCap(config);

        // Generic overload: the non-generic one throws unless LoggingMode is None.
        services.AddEmail<FinancialHorizonDbContext>(config, opt =>
        {
            opt.LoggingMode = isDevelopment
                ? EmailLoggingMode.FullLog
                : EmailLoggingMode.ExcludeContent;
            opt.Provider = isDevelopment
                ? EmailProvider.Console
                : EmailProvider.Microsoft;
        });

        services.AddNotifications<FinancialHorizonDbContext>(opt =>
        {
            opt.LoggingMode = NotificationLoggingMode.All;
            opt.CacheDurationHours = 24;
            opt.HardDeleteOnDismiss = false;
        });

        // config is required by encrypted cookies, which read Web:Cookies:DataProtection_Path.
        // The UI framework must match the safelist imported by Styles/app.css, or the tag
        // helpers emit class names the Tailwind build never generates.
        services.AddWebDefaults(
            config,
            useEncryptedCookies: true,
            configureClientIp: ipOpt =>
            {
                //Can trust due to deployment configuration
                ipOpt.TrustProxyHeaders = true;
            },
            uiFramework: UIFramework.CustomJCTailwind);

        services.AddCommunicationWeb(UIFramework.CustomJCTailwind);
        
        return services;
    }

    public static async Task<WebApplication> UseJCPackages(this WebApplication app)
    {
        // First, so the headers cover every response — including those a later
        // middleware short-circuits.
        app.UseWebDefaults();

        // Before authentication, so the compiled stylesheet and the design system's
        // scripts are not gated behind a sign-in.
        app.UseStaticFiles();

        // Authentication (and the silent token refresh), the IUserInfo projection,
        // authorisation, then the account rules — an order the rules depend on.
        app.UseCap();

        // Sign-in, both CAP callbacks, sign-out, and the three re-check endpoints.
        app.MapCap();

        await app.Services.MigrateDatabaseAsync<FinancialHorizonDbContext>();

        return app;
    }
}