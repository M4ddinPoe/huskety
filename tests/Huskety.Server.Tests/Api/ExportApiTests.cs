using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Huskety.Contracts;
using Huskety.Contracts.Export;

namespace Huskety.Server.Tests.Api;

/// <summary>GET /api/v1/export: genau die eigenen Daten ausserhalb des Papierkorbs, als Datei und passend zum Schema.</summary>
[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class ExportApiTests(PostgresFixture postgres)
{
    private static readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Export_EigeneDaten_EnthaeltGenauOrdnerListenUndAufgabenAusserhalbDesPapierkorbs()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var folder = await server.Anna.NewFolderAsync("Privat");
        var list = await server.Anna.NewListAsync("Einkauf", folder.Id);
        var task = await server.Anna.NewTaskAsync("Milch", list.Id);
        var inboxTask = await server.Anna.NewTaskAsync("Anrufen");
        var deletedTask = await server.Anna.NewTaskAsync("Weg", list.Id);
        await server.Anna.DeleteApiAsync(ApiClientExtensions.TaskUrl(deletedTask.Id));
        var deletedList = await server.Anna.NewListAsync("Alt");
        var taskOfDeletedList = await server.Anna.NewTaskAsync("Mit Liste weg", deletedList.Id);
        await server.Anna.DeleteApiAsync(ApiClientExtensions.ListUrl(deletedList.Id));
        await server.Bert.NewTaskAsync("Fremd");

        var (export, _) = await ExportAsync(server.Anna);

        var inbox = Assert.Single(export.Lists, item => item.IsInbox);
        Assert.Equal(folder.Id, Assert.Single(export.Folders).Id);
        Assert.Equal(new[] { inbox.Id, list.Id }.Order(), export.Lists.Select(item => item.Id).Order());
        Assert.Equal(new[] { task.Id, inboxTask.Id }.Order(), export.Tasks.Select(item => item.Id).Order());
        Assert.Equal(inbox.Id, export.Tasks.Single(item => item.Id == inboxTask.Id).ListId);
        Assert.Equal(folder.Id, export.Lists.Single(item => item.Id == list.Id).FolderId);
        Assert.DoesNotContain(export.Tasks, item => item.Id == taskOfDeletedList.Id || item.Title == "Fremd");
    }

    [Fact]
    public async Task Export_Aufgabe_EnthaeltNotizFaelligkeitErinnerungErledigtUndReihenfolge()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var task = await server.Anna.NewTaskAsync("Milch");
        await server.Anna.PatchJsonAsync(
            ApiClientExtensions.TaskUrl(task.Id),
            """{"note":"3 Liter","dueDate":"2026-12-24","dueTime":"09:00","reminderAt":"2026-12-24T08:30","completed":true,"sortOrder":7}""");
        var open = await server.Anna.NewTaskAsync("Offen");

        var (export, _) = await ExportAsync(server.Anna);

        var exported = export.Tasks.Single(item => item.Id == task.Id);
        Assert.Equal(("3 Liter", "2026-12-24", "09:00"), (exported.Note, exported.DueDate, exported.DueTime));
        Assert.Equal(("2026-12-24T08:30", true, 7L), (exported.ReminderAt, exported.Completed, exported.SortOrder));
        Assert.NotNull(exported.CompletedAt);
        Assert.Null(export.Tasks.Single(item => item.Id == open.Id).CompletedAt);
    }

    [Fact]
    public async Task Export_ListeInGeloeschtemOrdner_StehtOhneOrdnerImExport()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var folder = await server.Anna.NewFolderAsync("Alt");
        var list = await server.Anna.NewListAsync("Bleibt", folder.Id);
        await server.Anna.DeleteApiAsync(ApiClientExtensions.FolderUrl(folder.Id));

        var (export, _) = await ExportAsync(server.Anna);

        Assert.Empty(export.Folders);
        Assert.Null(export.Lists.Single(item => item.Id == list.Id).FolderId);
    }

    [Fact]
    public async Task Export_OhneDaten_LiefertNurDenEingang()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        await server.Anna.NewTaskAsync("Nur bei Anna");

        var (export, _) = await ExportAsync(server.Bert);

        Assert.Equal((ExportFormat.Name, ExportFormat.Version), (export.Format, export.FormatVersion));
        Assert.True(Assert.Single(export.Lists).IsInbox);
        Assert.Empty(export.Folders);
        Assert.Empty(export.Tasks);
    }

    [Fact]
    public async Task Export_Eingang_HatJeKontoEineStabileUuidV7()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);

        var (annaFirst, _) = await ExportAsync(server.Anna);
        var (annaSecond, _) = await ExportAsync(server.Anna);
        var (bert, _) = await ExportAsync(server.Bert);

        var annaInbox = Assert.Single(annaFirst.Lists).Id;
        Assert.Equal(annaInbox, Assert.Single(annaSecond.Lists).Id);
        Assert.NotEqual(annaInbox, Assert.Single(bert.Lists).Id);
        Assert.Equal(7, annaInbox.Version);
        Assert.Equal(7, Assert.Single(bert.Lists).Id.Version);
    }

    [Fact]
    public async Task Export_Dateiname_TraegtDasHeutigeDatumInDerZeitzoneDesKontos()
    {
        await using var server = await ApiTestServer.StartAsync(postgres, new FixedTimeProvider());
        await server.Anna.PatchJsonAsync(ApiRoutes.Account, """{"timeZone":"Pacific/Kiritimati"}""");

        var (anna, annaFile) = await ExportAsync(server.Anna);
        var (_, bertFile) = await ExportAsync(server.Bert);

        Assert.Equal("huskety-export-2026-12-25.json", annaFile);
        Assert.Equal("huskety-export-2026-12-24.json", bertFile);
        Assert.Equal(new DateTime(2026, 12, 24, 12, 0, 0, DateTimeKind.Utc), anna.ExportedAt);
    }

    [Fact]
    public async Task Export_OhneAnmeldung_LiefertUnauthorized()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        using var anonymous = server.Anonymous();

        var response = await anonymous.GetAsync(ApiRoutes.Export, _ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    /// <summary>Holt den Export, prueft ihn gegen das Schema und liefert ihn mit dem Dateinamen der Antwort.</summary>
    private static async Task<(HusketyExport Export, string? FileName)> ExportAsync(HttpClient client)
    {
        var response = await client.GetAsync(ApiRoutes.Export, _ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var disposition = response.Content.Headers.ContentDisposition;
        Assert.Equal("attachment", disposition?.DispositionType);

        var json = await response.Content.ReadAsStringAsync(_ct);
        ExportSchema.AssertValid(JsonNode.Parse(json)!);
        var export = (await response.Content.ReadFromJsonAsync<HusketyExport>(_ct))!;
        return (export, disposition?.FileName);
    }
}
