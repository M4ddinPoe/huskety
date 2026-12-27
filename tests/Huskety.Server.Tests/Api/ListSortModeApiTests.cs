using System.Net;
using System.Net.Http.Json;
using Huskety.Contracts;

namespace Huskety.Server.Tests.Api;

[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class ListSortModeApiTests(PostgresFixture postgres)
{
    private static readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Post_ListeOhneSortMode_StartetMitManual()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);

        var list = await server.Anna.NewListAsync("Einkauf");

        Assert.Equal("manual", list.SortMode);
    }

    [Fact]
    public async Task Post_ListeMitSortMode_UebernimmtDenWert()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);

        var response = await server.Anna.PostAsJsonAsync(
            ApiRoutes.Lists, new CreateListRequest(null, "Einkauf", null, null, null, null, "due"), _ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("due", (await response.ReadAsync<ListResponse>()).SortMode);
    }

    [Fact]
    public async Task Post_ListeMitUngueltigemSortMode_LiefertBadRequest()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);

        var response = await server.Anna.PostAsJsonAsync(
            ApiRoutes.Lists, new CreateListRequest(null, "Einkauf", null, null, null, null, "zufall"), _ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ProblemTypes.Validation, await response.ProblemTypeAsync());
    }

    [Fact]
    public async Task Patch_SortMode_AendertDenWertUndNullSetztAufManualZurueck()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var list = await server.Anna.NewListAsync("Einkauf");
        var url = ApiClientExtensions.ListUrl(list.Id);

        var due = await server.Anna.PatchJsonAsync(url, """{"sortMode":"due"}""").ReadAsync<ListResponse>();
        var reset = await server.Anna.PatchJsonAsync(url, """{"sortMode":null}""").ReadAsync<ListResponse>();

        Assert.Equal(("due", "manual"), (due.SortMode, reset.SortMode));
        Assert.Equal("Einkauf", reset.Name);
    }

    [Theory]
    [InlineData("""{"sortMode":"zufall"}""")]
    [InlineData("""{"sortMode":5}""")]
    public async Task Patch_UngueltigerSortMode_LiefertBadRequestUndLaesstDenWertUnberuehrt(string json)
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var list = await server.Anna.NewListAsync("Einkauf");
        var url = ApiClientExtensions.ListUrl(list.Id);
        await server.Anna.PatchJsonAsync(url, """{"sortMode":"due"}""");

        var response = await server.Anna.PatchJsonAsync(url, json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("due", (await server.Anna.GetApiAsync(url).ReadAsync<ListResponse>()).SortMode);
    }
}
