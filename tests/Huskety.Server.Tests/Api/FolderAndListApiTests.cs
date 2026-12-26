using System.Net;
using System.Net.Http.Json;
using Huskety.Contracts;
using Huskety.Server.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.Server.Tests.Api;

[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class FolderAndListApiTests(PostgresFixture postgres)
{
    private static readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Post_NeuerOrdner_LiefertCreatedMitAdresseUndKannGelesenWerden()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);

        var response = await server.Anna.PostAsJsonAsync(ApiRoutes.Folders, new CreateFolderRequest(null, "  Arbeit ", 7), _ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.ReadAsync<FolderResponse>();
        Assert.Equal($"{ApiRoutes.Folders}/{created.Id}", response.Headers.Location?.ToString());
        Assert.Equal("Arbeit", created.Name);
        Assert.Equal(7, created.SortOrder);
        Assert.Equal(created, await server.Anna.GetApiAsync(ApiClientExtensions.FolderUrl(created.Id)).ReadAsync<FolderResponse>());
    }

    [Fact]
    public async Task Post_MitVorhandenerId_LiefertConflict()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var id = Guid.NewGuid();
        await server.Anna.PostAsJsonAsync(ApiRoutes.Folders, new CreateFolderRequest(id, "Eins", null), _ct);

        var second = await server.Bert.PostAsJsonAsync(ApiRoutes.Folders, new CreateFolderRequest(id, "Zwei", null), _ct);

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal(ProblemTypes.AlreadyExists, await second.ProblemTypeAsync());
    }

    [Fact]
    public async Task Post_GleichzeitigMitDerselbenId_LegtGenauEinenAnUndMeldetDenRestAlsConflict()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var id = Guid.NewGuid();
        var requests = Enumerable.Range(0, 12).Select(index =>
            Task.Run(() => server.Anna.PostAsJsonAsync(ApiRoutes.Folders, new CreateFolderRequest(id, $"Ordner {index}", null), _ct), _ct));

        var responses = await Task.WhenAll(requests);

        Assert.Equal(1, responses.Count(response => response.StatusCode == HttpStatusCode.Created));
        Assert.Equal(responses.Length - 1, responses.Count(response => response.StatusCode == HttpStatusCode.Conflict));
        var page = await server.Anna.GetApiAsync(ApiRoutes.Folders).ReadAsync<Page<FolderResponse>>();
        Assert.Single(page.Items);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task Post_OrdnerOhneName_LiefertValidierungsfehlerProFeld(string? name)
    {
        await using var server = await ApiTestServer.StartAsync(postgres);

        var response = await server.Anna.PostAsJsonAsync(ApiRoutes.Folders, new CreateFolderRequest(null, name, null), _ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ProblemTypes.Validation, await response.ProblemTypeAsync());
        Assert.Contains("\"name\"", await response.Content.ReadAsStringAsync(_ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Post_NameLaenger100_LiefertBadRequest()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);

        var response = await server.Anna.PostAsJsonAsync(ApiRoutes.Lists, new CreateListRequest(null, new string('x', 101), null, null, null, null), _ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Patch_Ordner_AendertNurGesendeteFelder()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var folder = await server.Anna.PostAsJsonAsync(ApiRoutes.Folders, new CreateFolderRequest(null, "Alt", 5), _ct).ReadAsync<FolderResponse>();

        var patched = await server.Anna.PatchJsonAsync(ApiClientExtensions.FolderUrl(folder.Id), """{"name":"Neu"}""").ReadAsync<FolderResponse>();

        Assert.Equal("Neu", patched.Name);
        Assert.Equal(5, patched.SortOrder);
        Assert.True(patched.UpdatedAt >= folder.UpdatedAt);
    }

    [Theory]
    [InlineData("""{"name":null}""")]
    [InlineData("""{"sortOrder":null}""")]
    [InlineData("""{"unbekannt":1}""")]
    [InlineData("""{"name":5}""")]
    [InlineData("""[1]""")]
    public async Task Patch_Ordner_UngueltigerRumpf_LiefertBadRequest(string json)
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var folder = await server.Anna.NewFolderAsync("Alt");

        var response = await server.Anna.PatchJsonAsync(ApiClientExtensions.FolderUrl(folder.Id), json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ProblemTypes.Validation, await response.ProblemTypeAsync());
    }

    [Fact]
    public async Task Patch_KeinJson_LiefertBadRequest()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var folder = await server.Anna.NewFolderAsync("Alt");

        var response = await server.Anna.PatchJsonAsync(ApiClientExtensions.FolderUrl(folder.Id), "{kaputt");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Patch_FalscherContentType_LiefertUnsupportedMediaType()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var folder = await server.Anna.NewFolderAsync("Alt");
        var request = new HttpRequestMessage(HttpMethod.Patch, ApiClientExtensions.FolderUrl(folder.Id))
        {
            Content = new StringContent("""{"name":"Neu"}""", System.Text.Encoding.UTF8, "text/plain"),
        };

        var response = await server.Anna.SendAsync(request, _ct);

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
    }

    [Fact]
    public async Task Patch_Zeitstempel_TragenDieSitzungAlsGeraetNurFuerGesendeteFelder()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var folder = await server.Anna.PostAsJsonAsync(ApiRoutes.Folders, new CreateFolderRequest(null, "Alt", 1), _ct).ReadAsync<FolderResponse>();
        var sessions = await server.Anna.GetApiAsync(ApiRoutes.Sessions).ReadAsync<List<SessionResponse>>();
        await Task.Delay(20, _ct);

        await server.Anna.PatchJsonAsync(ApiClientExtensions.FolderUrl(folder.Id), """{"name":"Neu"}""");

        await using var scope = server.Services.CreateAsyncScope();
        var row = await scope.ServiceProvider.GetRequiredService<HusketyDbContext>().Folders.SingleAsync(_ct);
        Assert.Equal(sessions.Single(session => session.Current).Id.ToString("D"), row.Name.Device);
        Assert.True(row.Name.ChangedAt > row.SortOrder.ChangedAt);
    }

    [Fact]
    public async Task Delete_Ordner_LegtInPapierkorbBehaeltListenUndKannWiederhergestelltWerden()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var folder = await server.Anna.NewFolderAsync("Ordner");
        var list = await server.Anna.NewListAsync("Liste", folder.Id);

        var deleted = await server.Anna.DeleteApiAsync(ApiClientExtensions.FolderUrl(folder.Id));

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await server.Anna.GetApiAsync(ApiClientExtensions.FolderUrl(folder.Id))).StatusCode);
        Assert.Empty((await server.Anna.GetApiAsync(ApiRoutes.Folders).ReadAsync<Page<FolderResponse>>()).Items);
        Assert.Null((await server.Anna.GetApiAsync(ApiClientExtensions.ListUrl(list.Id)).ReadAsync<ListResponse>()).FolderId);
        Assert.Equal(HttpStatusCode.NotFound, (await server.Anna.PatchJsonAsync(ApiClientExtensions.FolderUrl(folder.Id), """{"name":"x"}""")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await server.Anna.DeleteApiAsync(ApiClientExtensions.FolderUrl(folder.Id))).StatusCode);

        var restored = await server.Anna.PostEmptyAsync(ApiClientExtensions.FolderUrl(folder.Id) + "/restore").ReadAsync<FolderResponse>();
        Assert.Equal("Ordner", restored.Name);
        Assert.Single((await server.Anna.GetApiAsync(ApiRoutes.Folders).ReadAsync<Page<FolderResponse>>()).Items);
    }

    [Fact]
    public async Task Delete_Liste_NimmtAufgabenMitUndRestoreStelltNurDieMitgeloeschtenWiederHer()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var list = await server.Anna.NewListAsync("Liste");
        var kept = await server.Anna.NewTaskAsync("Mit", list.Id);
        var earlier = await server.Anna.NewTaskAsync("Schon vorher weg", list.Id);
        await server.Anna.DeleteApiAsync(ApiClientExtensions.TaskUrl(earlier.Id));
        await Task.Delay(20, _ct);

        await server.Anna.DeleteApiAsync(ApiClientExtensions.ListUrl(list.Id));

        Assert.Equal(HttpStatusCode.NotFound, (await server.Anna.GetApiAsync(ApiClientExtensions.TaskUrl(kept.Id))).StatusCode);
        await server.Anna.PostEmptyAsync(ApiClientExtensions.ListUrl(list.Id) + "/restore");
        Assert.Equal(HttpStatusCode.OK, (await server.Anna.GetApiAsync(ApiClientExtensions.TaskUrl(kept.Id))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await server.Anna.GetApiAsync(ApiClientExtensions.TaskUrl(earlier.Id))).StatusCode);
    }

    [Fact]
    public async Task Restore_Liste_OrdnerImPapierkorb_LandetAufObersterEbene()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var folder = await server.Anna.NewFolderAsync("Ordner");
        var list = await server.Anna.NewListAsync("Liste", folder.Id);
        await server.Anna.DeleteApiAsync(ApiClientExtensions.ListUrl(list.Id));
        await server.Anna.DeleteApiAsync(ApiClientExtensions.FolderUrl(folder.Id));

        var restored = await server.Anna.PostEmptyAsync(ApiClientExtensions.ListUrl(list.Id) + "/restore").ReadAsync<ListResponse>();

        Assert.Null(restored.FolderId);
    }

    [Fact]
    public async Task Restore_Liste_OrdnerNochVorhanden_BleibtImOrdner()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var folder = await server.Anna.NewFolderAsync("Ordner");
        var list = await server.Anna.NewListAsync("Liste", folder.Id);
        await server.Anna.DeleteApiAsync(ApiClientExtensions.ListUrl(list.Id));

        var restored = await server.Anna.PostEmptyAsync(ApiClientExtensions.ListUrl(list.Id) + "/restore").ReadAsync<ListResponse>();

        Assert.Equal(folder.Id, restored.FolderId);
    }

    [Fact]
    public async Task Restore_Ordner_StelltDieZuordnungDerListenNichtWiederHer()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var folder = await server.Anna.NewFolderAsync("Ordner");
        var list = await server.Anna.NewListAsync("Liste", folder.Id);
        await server.Anna.DeleteApiAsync(ApiClientExtensions.FolderUrl(folder.Id));

        await server.Anna.PostEmptyAsync(ApiClientExtensions.FolderUrl(folder.Id) + "/restore");

        var reloaded = await server.Anna.GetApiAsync(ApiClientExtensions.ListUrl(list.Id)).ReadAsync<ListResponse>();
        Assert.Null(reloaded.FolderId);
    }

    [Fact]
    public async Task Patch_Liste_VerschiebtInOrdnerUndLeertFelder()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var folder = await server.Anna.NewFolderAsync("Ordner");
        var list = await server.Anna.PostAsJsonAsync(
            ApiRoutes.Lists, new CreateListRequest(null, "Liste", null, "green", "shopping-cart", null), _ct).ReadAsync<ListResponse>();

        var moved = await server.Anna.PatchJsonAsync(
            ApiClientExtensions.ListUrl(list.Id), $$"""{"folderId":"{{folder.Id}}","color":null}""").ReadAsync<ListResponse>();

        Assert.Equal(folder.Id, moved.FolderId);
        Assert.Null(moved.Color);
        Assert.Equal("shopping-cart", moved.Icon);
    }
}
