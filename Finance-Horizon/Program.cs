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

var app = builder.Build();

await app.UseJCPackages();

// Publishes the role catalogue to CAP once. Left at throwOnFail: true so a wrong
// secret or an unreachable CAP stops startup rather than surfacing at the first
// sign-in — an application that starts has proved it can reach CAP as itself.
await app.SyncCapRolesAsync<AppRoles>();

app.MapRazorPages();

app.Run();
