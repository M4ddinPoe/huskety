using Huskety.Server.Api.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Localization;

namespace Huskety.Server.Api.Composition;

/// <summary>Anmeldung, Richtlinien, Verwaltungsseite (Razor Pages) und Sprachen.</summary>
internal static class SecurityComposition
{
    /// <summary>Sprachen der Verwaltungsseite und der ntfy-Nachrichten, die erste ist die Standardsprache.</summary>
    internal static IReadOnlyList<string> Languages { get; } = ["en", "da", "de", "es", "fr", "it", "nb"];

    private static readonly string[] _cultures = [.. Languages];

    public static IServiceCollection AddHusketySecurity(this IServiceCollection services)
    {
        const string session = SessionAuthenticationHandler.SchemeName;
        services.AddAuthentication(options => options.DefaultScheme = AdminCookie.Scheme)
            .AddScheme<AuthenticationSchemeOptions, SessionAuthenticationHandler>(session, _ => { })
            .AddCookie(AdminCookie.Scheme, AdminCookie.Configure);
        services.AddAuthorizationBuilder()
            .AddPolicy(ApiPolicies.Session, policy => policy
                .AddAuthenticationSchemes(session)
                .RequireAuthenticatedUser()
                .AddRequirements(new SessionOnlyRequirement()))
            .AddPolicy(ApiPolicies.User, policy => policy
                .AddAuthenticationSchemes(session)
                .RequireAuthenticatedUser()
                .AddRequirements(new PasswordChangedRequirement()))
            .AddPolicy(ApiPolicies.Interactive, policy => policy
                .AddAuthenticationSchemes(session)
                .RequireAuthenticatedUser()
                .AddRequirements(new PasswordChangedRequirement(), new SessionOnlyRequirement()))
            .AddPolicy(ApiPolicies.Write, policy => policy
                .AddAuthenticationSchemes(session)
                .RequireAuthenticatedUser()
                .AddRequirements(new PasswordChangedRequirement(), new WriteRequirement()))
            .AddPolicy(ApiPolicies.Admin, policy => policy
                .AddAuthenticationSchemes(AdminCookie.Scheme)
                .RequireAuthenticatedUser()
                .RequireRole(AccountClaims.AdminRole));
        services.AddSingleton<IAuthorizationHandler, PasswordChangedRequirement>();
        services.AddSingleton<IAuthorizationHandler, SessionOnlyRequirement>();
        services.AddSingleton<IAuthorizationHandler, WriteRequirement>();
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, ProblemAuthorizationResultHandler>();
        services.AddLocalization();
        services.AddRazorPages(options =>
        {
            options.Conventions.AuthorizeFolder("/Admin", ApiPolicies.Admin);
            options.Conventions.AllowAnonymousToPage("/Admin/Login");
            options.Conventions.AddFolderApplicationModelConvention(
                "/Admin", model => model.Filters.Add(new AdminPasswordChangeFilter()));
        });
        return services;
    }

    public static WebApplication UseHusketySecurity(this WebApplication app)
    {
        app.UseRequestLocalization(Localization());
        app.Use(AdminResponseHeaders);
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseAntiforgery();
        app.MapRazorPages();
        return app;
    }

    private static RequestLocalizationOptions Localization()
    {
        var options = new RequestLocalizationOptions()
            .SetDefaultCulture(_cultures[0])
            .AddSupportedCultures(_cultures)
            .AddSupportedUICultures(_cultures);
        var header = options.RequestCultureProviders.OfType<AcceptLanguageHeaderRequestCultureProvider>().Single();
        options.RequestCultureProviders[options.RequestCultureProviders.IndexOf(header)] =
            new NorwegianAcceptLanguageProvider { Options = options };
        return options;
    }

    // Kein JavaScript, keine fremden Quellen. Kein Zwischenspeichern, weil Seiten ein Einmal-Passwort zeigen koennen.
    private static Task AdminResponseHeaders(HttpContext context, RequestDelegate next)
    {
        if (context.Request.Path.StartsWithSegments("/admin", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers.CacheControl = "no-store";
                headers.ContentSecurityPolicy =
                    "default-src 'none'; style-src 'unsafe-inline'; form-action 'self'; frame-ancestors 'none'; base-uri 'none'";
                headers.XContentTypeOptions = "nosniff";
                headers["Referrer-Policy"] = "no-referrer";
                return Task.CompletedTask;
            });
        }

        return next(context);
    }
}
