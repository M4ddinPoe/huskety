using System.Net;
using Huskety.Contracts;

namespace Huskety.Server.Tests.Api;

[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class AccountApiTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Get_OhneZeitzone_LiefertStandardzeitzoneDesServers()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);

        var account = await server.Anna.GetApiAsync(ApiRoutes.Account).ReadAsync<AccountResponse>();

        Assert.Null(account.TimeZone);
        Assert.False(string.IsNullOrEmpty(account.EffectiveTimeZone));
    }

    [Fact]
    public async Task Patch_Zeitzone_WirdGespeichertUndMitNullZurueckgesetzt()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);

        var set = await server.Anna.PatchJsonAsync(ApiRoutes.Account, """{"timeZone":"Europe/Berlin"}""").ReadAsync<AccountResponse>();
        var reset = await server.Anna.PatchJsonAsync(ApiRoutes.Account, """{"timeZone":null}""").ReadAsync<AccountResponse>();

        Assert.Equal(("Europe/Berlin", "Europe/Berlin"), (set.TimeZone, set.EffectiveTimeZone));
        Assert.Null(reset.TimeZone);
    }

    [Theory]
    [InlineData("""{"timeZone":"Mitteleuropa"}""")]
    [InlineData("""{"timeZone":5}""")]
    [InlineData("""{"name":"x"}""")]
    public async Task Patch_Ungueltig_LiefertBadRequest(string json)
    {
        await using var server = await ApiTestServer.StartAsync(postgres);

        var response = await server.Anna.PatchJsonAsync(ApiRoutes.Account, json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ProblemTypes.Validation, await response.ProblemTypeAsync());
    }
}
