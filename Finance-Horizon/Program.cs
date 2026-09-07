using Finance_Horizon.Authentication;
using Finance_Horizon.Extensions;
using JC.CAP.Extensions;
using JC.Core.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddJCPackages(builder.Configuration, builder.Environment.IsDevelopment());

var app = builder.Build();

app.UseJCPackages();

// Publishes the role catalogue to CAP once. Left at throwOnFail: true so a wrong
// secret or an unreachable CAP stops startup rather than surfacing at the first
// sign-in — an application that starts has proved it can reach CAP as itself.
await app.SyncCapRolesAsync<AppRoles>();

app.MapGet("/", () => "Hello World!");

// Temporary: the documented way to verify a CAP integration. Hitting it unauthenticated
// should redirect to CAP, and after signing in should report the user with Authority "CAP".
// Delete once there are real pages to prove it against.
app.MapGet("/me", (IUserInfo user) => new
{
    user.UserId,
    user.Username,
    Authority = user.Authority.ToString()
}).RequireAuthorization();

app.Run();
