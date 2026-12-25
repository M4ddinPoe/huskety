using System.Net;
using System.Net.Http.Json;
using Huskety.Contracts;
using Huskety.Server.Application;

namespace Huskety.Server.Tests;

public sealed class InfoEndpointTests
{
    [Fact]
    public async Task Info_OhneAnmeldung_LiefertVersionen()
    {
        await using var factory = new TestServerFactory("Host=localhost;Database=unused");
        using var client = factory.CreateClient();

        var response = await client.GetAsync(ApiRoutes.Info, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<InfoResponse>(TestContext.Current.CancellationToken);
        Assert.Equal(ServerInfo.MinAppVersion, body?.MinAppVersion);
        Assert.Equal(1, body?.ApiVersion);
        Assert.True(Version.TryParse(body?.ServerVersion, out _));
    }

    [Theory]
    [InlineData("GET", "/api/v1/auth/sessions")]
    [InlineData("POST", "/api/v1/auth/logout")]
    [InlineData("DELETE", "/api/v1/auth/sessions/0195f3a0-0000-7000-8000-000000000001")]
    public async Task Sitzungsadressen_OhneAnmeldung_ErgebenFehler401(string method, string path)
    {
        await using var factory = new TestServerFactory("Host=localhost;Database=unused");
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), path);

        var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
