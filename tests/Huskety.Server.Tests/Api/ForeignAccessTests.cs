using System.Net;
using System.Net.Http.Json;
using Huskety.Contracts;

namespace Huskety.Server.Tests.Api;

/// <summary>Jeder Endpunkt: Bert kann Eintraege von Anna nicht lesen, aendern oder loeschen (404, nichts veraendert).</summary>
[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class ForeignAccessTests(PostgresFixture postgres)
{
    private static readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Folders_FremderNutzer_KannNichtLesenAendernLoeschenOderWiederherstellen()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var folder = await server.Anna.NewFolderAsync("Privat");
        var url = ApiClientExtensions.FolderUrl(folder.Id);

        Assert.Equal(HttpStatusCode.NotFound, (await server.Bert.GetApiAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await server.Bert.PatchJsonAsync(url, """{"name":"Fremd"}""")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await server.Bert.DeleteApiAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await server.Bert.PostEmptyAsync(url + "/restore")).StatusCode);
        Assert.Empty((await server.Bert.GetApiAsync(ApiRoutes.Folders).ReadAsync<Page<FolderResponse>>()).Items);
        Assert.Equal("Privat", (await server.Anna.GetApiAsync(url).ReadAsync<FolderResponse>()).Name);
    }

    [Fact]
    public async Task Lists_FremderNutzer_KannNichtLesenAendernLoeschenOderWiederherstellen()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var list = await server.Anna.NewListAsync("Privat");
        var url = ApiClientExtensions.ListUrl(list.Id);

        Assert.Equal(HttpStatusCode.NotFound, (await server.Bert.GetApiAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await server.Bert.PatchJsonAsync(url, """{"name":"Fremd"}""")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await server.Bert.DeleteApiAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await server.Bert.PostEmptyAsync(url + "/restore")).StatusCode);
        Assert.Empty((await server.Bert.GetApiAsync(ApiRoutes.Lists).ReadAsync<Page<ListResponse>>()).Items);
        Assert.Equal("Privat", (await server.Anna.GetApiAsync(url).ReadAsync<ListResponse>()).Name);
    }

    [Fact]
    public async Task Tasks_FremderNutzer_KannNichtLesenAendernLoeschenOderWiederherstellen()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var task = await server.Anna.NewTaskAsync("Geheim");
        var url = ApiClientExtensions.TaskUrl(task.Id);

        Assert.Equal(HttpStatusCode.NotFound, (await server.Bert.GetApiAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await server.Bert.PatchJsonAsync(url, """{"title":"Fremd"}""")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await server.Bert.DeleteApiAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await server.Bert.PostEmptyAsync(url + "/restore")).StatusCode);
        Assert.Empty((await server.Bert.GetApiAsync(ApiRoutes.Tasks).ReadAsync<Page<TaskResponse>>()).Items);
        Assert.Equal("Geheim", (await server.Anna.GetApiAsync(url).ReadAsync<TaskResponse>()).Title);
    }

    [Fact]
    public async Task Tasks_FremdeListeOderOrdner_WirdAlsUnbekanntAbgewiesen()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var list = await server.Anna.NewListAsync("Anna");
        var folder = await server.Anna.NewFolderAsync("Anna");

        var task = await server.Bert.PostAsJsonAsync(
            ApiRoutes.Tasks, new CreateTaskRequest(null, list.Id, "Fremd", null, null, null, null, null, null), _ct);
        var newList = await server.Bert.PostAsJsonAsync(
            ApiRoutes.Lists, new CreateListRequest(null, "Fremd", folder.Id, null, null, null), _ct);

        Assert.Equal(HttpStatusCode.BadRequest, task.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, newList.StatusCode);
    }

    [Fact]
    public async Task Loeschen_FremdeListe_LaesstAufgabenDesEigentuemersUnberuehrt()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var list = await server.Anna.NewListAsync("Anna");
        var task = await server.Anna.NewTaskAsync("Bleibt", list.Id);

        await server.Bert.DeleteApiAsync(ApiClientExtensions.ListUrl(list.Id));

        Assert.Equal(HttpStatusCode.OK, (await server.Anna.GetApiAsync(ApiClientExtensions.TaskUrl(task.Id))).StatusCode);
    }

    [Fact]
    public async Task Account_JederNutzer_SiehtNurDieEigeneZeitzone()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        await server.Anna.PatchJsonAsync(ApiRoutes.Account, """{"timeZone":"Europe/Berlin"}""");

        var bert = await server.Bert.GetApiAsync(ApiRoutes.Account).ReadAsync<AccountResponse>();

        Assert.Null(bert.TimeZone);
    }

    [Theory]
    [InlineData("GET", ApiRoutes.Folders)]
    [InlineData("POST", ApiRoutes.Folders)]
    [InlineData("GET", ApiRoutes.Lists)]
    [InlineData("POST", ApiRoutes.Lists)]
    [InlineData("GET", ApiRoutes.Tasks)]
    [InlineData("POST", ApiRoutes.Tasks)]
    [InlineData("GET", ApiRoutes.Account)]
    [InlineData("PATCH", ApiRoutes.Account)]
    public async Task Endpunkt_OhneAnmeldung_LiefertUnauthorized(string method, string url)
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        using var anonymous = server.Anonymous();

        var response = await anonymous.SendAsync(new HttpRequestMessage(new HttpMethod(method), url), _ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
