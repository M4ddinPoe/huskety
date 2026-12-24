using System.Net;
using System.Net.Http.Json;
using Huskety.Contracts;

namespace Huskety.Server.Tests;

public sealed class StatusEndpointTests
{
    [Fact]
    public async Task Status_OhneAnmeldung_LiefertOk()
    {
        await using var factory = new TestServerFactory("Host=localhost;Database=unused");
        using var client = factory.CreateClient();

        var response = await client.GetAsync(ApiRoutes.Status, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<StatusResponse>(TestContext.Current.CancellationToken);
        Assert.Equal("ok", body?.Status);
    }
}
