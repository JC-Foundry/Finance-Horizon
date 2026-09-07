using Finance_Horizon.Authentication;
using Finance_Horizon.Extensions;
using Finance_Horizon.Services;
using JC.CAP.Extensions;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);

// Syncfusion licence — before anything can touch a Syncfusion component.
Syncfusion.Licensing.SyncfusionLicenseProvider.RegisterLicense(
    builder.Configuration["SYNCFUSION_KEY"]);

builder.Services.AddJCPackages(builder.Configuration, builder.Environment.IsDevelopment());

builder.Services.AddRazorPages();

// The account URLs the navigation bar and the landing page both render.
builder.Services.AddScoped<AccountLinkService>();

// Authenticated by default. A fallback policy applies only where an endpoint carries no
// authorisation metadata of its own, so [AllowAnonymous] is the escape hatch — including on
// the CAP endpoints, every one of which declares it and so stays reachable for sign-in.
builder.Services.AddAuthorization(options =>
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build());

var app = builder.Build();

await app.UseJCPackages();

// Publishes the role catalogue to CAP once. Left at throwOnFail: true so a wrong
// secret or an unreachable CAP stops startup rather than surfacing at the first
// sign-in — an application that starts has proved it can reach CAP as itself.
await app.SyncCapRolesAsync<AppRoles>();

app.MapRazorPages();

app.Run();
