using Huskety.Server.Application.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Huskety.Server.Api.Security;

/// <summary>Cookie-Anmeldung der Verwaltungsseite. Jede Anfrage prueft den Sicherheitsstempel des Kontos.</summary>
internal static class AdminCookie
{
    public const string Scheme = "HusketyAdminCookie";
    public const string LoginPath = "/admin/login";

    public static void Configure(CookieAuthenticationOptions options)
    {
        options.Cookie.Name = "huskety_admin";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.LoginPath = LoginPath;
        options.AccessDeniedPath = LoginPath;
        options.Events.OnValidatePrincipal = ValidateAsync;
    }

    private static async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        var principal = context.Principal;
        var stamp = principal?.FindFirst(AccountClaims.SecurityStamp)?.Value;
        if (principal?.UserId() is not { } userId || stamp is null)
        {
            await RejectAsync(context);
            return;
        }

        var authentication = context.HttpContext.RequestServices.GetRequiredService<IAuthenticationUseCase>();
        var identity = await authentication.ValidateAdminAsync(userId, stamp, context.HttpContext.RequestAborted);
        if (identity is null)
        {
            await RejectAsync(context);
        }
    }

    private static async Task RejectAsync(CookieValidatePrincipalContext context)
    {
        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(Scheme);
    }
}
