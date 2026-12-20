using System.Net;
using System.Net.Http.Json;
using Huskety.Contracts;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Huskety.Server.Tests;

public sealed class StatusEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public StatusEndpointTests(WebApplicationFactory<Program> factory) => _factory = factory;

    [Fact]
    public async Task Status_OhneAnmeldung_LiefertOk()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync(ApiRoutes.Status, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<StatusResponse>(TestContext.Current.CancellationToken);
        Assert.Equal("ok", body?.Status);
    }
}
