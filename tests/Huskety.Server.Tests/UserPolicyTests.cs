using System.Security.Claims;
using Huskety.Server.Api.Composition;
using Huskety.Server.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.Server.Tests;

public sealed class UserPolicyTests
{
    [Fact]
    public async Task AuthorizeAsync_EinmalPasswortAusstehend_SchlaegtMitPasswortGrundFehl()
    {
        var result = await AuthorizeAsync(mustChange: true);

        Assert.False(result.Succeeded);
        Assert.Contains(
            result.Failure!.FailureReasons,
            reason => reason.Message == PasswordChangedRequirement.FailureMessage);
    }

    [Fact]
    public async Task AuthorizeAsync_PasswortGewechselt_Erfolgreich()
    {
        var result = await AuthorizeAsync(mustChange: false);

        Assert.True(result.Succeeded);
    }

    private static async Task<AuthorizationResult> AuthorizeAsync(bool mustChange)
    {
        using var provider = new ServiceCollection()
            .AddLogging()
            .AddHusketySecurity()
            .BuildServiceProvider();
        var claims = new List<Claim> { new(ClaimTypes.Name, "nutzer") };
        if (mustChange)
        {
            claims.Add(new Claim(AccountClaims.MustChangePassword, "true"));
        }

        var user = new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
        var service = provider.GetRequiredService<IAuthorizationService>();

        return await service.AuthorizeAsync(user, null, ApiPolicies.User);
    }
}
