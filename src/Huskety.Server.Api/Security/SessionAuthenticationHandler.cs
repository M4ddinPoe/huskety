using System.Net.Http.Headers;
using System.Text.Encodings.Web;
using Huskety.Server.Application.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Huskety.Server.Api.Security;

/// <summary>Meldet API-Aufrufe mit Sitzungstoken oder Zugriffstoken (<c>hky_</c>) aus <c>Authorization: Bearer</c> an.</summary>
internal sealed class SessionAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IAuthenticationUseCase authentication,
    IAccessTokenUseCase accessTokens) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "HusketySession";

    private const string _accessTokenPrefix = "hky_";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!AuthenticationHeaderValue.TryParse(Request.Headers.Authorization, out var header)
            || !string.Equals(header.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrEmpty(header.Parameter))
        {
            return AuthenticateResult.NoResult();
        }

        var identity = header.Parameter.StartsWith(_accessTokenPrefix, StringComparison.Ordinal)
            ? await accessTokens.AuthenticateAsync(header.Parameter, Context.RequestAborted)
            : await authentication.AuthenticateSessionAsync(header.Parameter, Context.RequestAborted);
        return identity is null
            ? AuthenticateResult.Fail("Invalid session.")
            : AuthenticateResult.Success(new AuthenticationTicket(AccountClaims.ToPrincipal(identity, SchemeName), SchemeName));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = "Bearer";
        return Task.CompletedTask;
    }
}
