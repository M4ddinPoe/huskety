using System.Net;
using Huskety.Contracts;
using Huskety.Contracts.Export;
using static Huskety.Server.Tests.Api.ImportClientExtensions;

namespace Huskety.Server.Tests.Api;

/// <summary>POST /api/v1/import: legt nur Neues an, ueberschreibt nie etwas und verteilt das Angelegte ueber den Abgleich.</summary>
[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class ImportApiTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Import_ExportEinesAnderenServers_LegtImLeerenKontoAllesMitDenselbenIdsUndWertenAn()
    {
        await using var source = await ApiTestServer.StartAsync(postgres);
        var folder = await source.Anna.NewFolderAsync("Privat");
        var list = await source.Anna.NewListAsync("Einkauf", folder.Id);
        var task = await source.Anna.NewTaskAsync("Milch", list.Id);
        await source.Anna.PatchJsonAsync(
            ApiClientExtensions.TaskUrl(task.Id),
            """{"note":"3 Liter","dueDate":"2026-12-24","dueTime":"09:00","reminderAt":"2026-12-24T08:30","completed":true,"sortOrder":7}""");
        var inboxTask = await source.Anna.NewTaskAsync("Anrufen");
        var exported = await source.Anna.ExportAsync();
        await using var target = await ApiTestServer.StartAsync(postgres);

        var counts = await target.Anna.ImportAsync(await source.Anna.ExportJsonAsync());

        Assert.Equal(new ImportResponse(new(1, 0), new(1, 0), new(2, 0)), counts);
        var imported = await target.Anna.ExportAsync();
        var targetInbox = Assert.Single(imported.Lists, item => item.IsInbox).Id;
        Assert.Equal(exported.Folders.Select(Comparable), imported.Folders.Select(Comparable));
        Assert.Equal(exported.Lists.Where(item => !item.IsInbox).Select(Comparable), imported.Lists.Where(item => !item.IsInbox).Select(Comparable));
        Assert.Equal(Comparable(exported.Tasks.Single(item => item.Id == task.Id)), Comparable(imported.Tasks.Single(item => item.Id == task.Id)));
        Assert.Equal(targetInbox, imported.Tasks.Single(item => item.Id == inboxTask.Id).ListId);
    }

    [Fact]
    public async Task Import_ZweitesMal_UeberspringtAllesUndAendertNichts()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var file = ToJson(FileWith(
            Guid.CreateVersion7(),
            [FolderEntry(Guid.CreateVersion7(), "Privat")],
            [ListEntry(Guid.CreateVersion7(), "Einkauf")],
            [TaskEntry(Guid.CreateVersion7(), Guid.CreateVersion7(), "Milch")]));
        await server.Anna.ImportAsync(file);
        var before = await server.Anna.ExportJsonAsync();

        var counts = await server.Anna.ImportAsync(file);

        Assert.Equal(new ImportResponse(new(0, 1), new(0, 1), new(0, 1)), counts);
        Assert.Equal(Without(before, "exportedAt"), Without(await server.Anna.ExportJsonAsync(), "exportedAt"));
    }

    [Fact]
    public async Task Import_FremdeUndGeloeschteIds_WerdenUebersprungenOhneFremdeDatenZuAendern()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var bertList = await server.Bert.NewListAsync("Bert-Liste");
        var bertTask = await server.Bert.NewTaskAsync("Bert-Aufgabe", bertList.Id);
        var annaDeleted = await server.Anna.NewTaskAsync("Alt");
        await server.Anna.DeleteApiAsync(ApiClientExtensions.TaskUrl(annaDeleted.Id));
        var inbox = Guid.CreateVersion7();
        var newTask = Guid.CreateVersion7();

        var counts = await server.Anna.ImportAsync(ToJson(FileWith(
            inbox,
            lists: [ListEntry(bertList.Id, "Gekapert")],
            tasks: [TaskEntry(bertTask.Id, inbox, "Gekapert"), TaskEntry(annaDeleted.Id, inbox, "Neu"), TaskEntry(newTask, bertList.Id, "In fremder Liste")])));

        Assert.Equal(new ImportResponse(new(0, 0), new(0, 1), new(1, 2)), counts);
        Assert.Equal("Bert-Liste", (await server.Bert.GetApiAsync(ApiClientExtensions.ListUrl(bertList.Id)).ReadAsync<ListResponse>()).Name);
        var bertTaskNow = await server.Bert.GetApiAsync(ApiClientExtensions.TaskUrl(bertTask.Id)).ReadAsync<TaskResponse>();
        Assert.Equal(("Bert-Aufgabe", bertList.Id), (bertTaskNow.Title, bertTaskNow.ListId));
        Assert.Equal(HttpStatusCode.NotFound, (await server.Anna.GetApiAsync(ApiClientExtensions.TaskUrl(annaDeleted.Id))).StatusCode);
        var annaTask = await server.Anna.GetApiAsync(ApiClientExtensions.TaskUrl(newTask)).ReadAsync<TaskResponse>();
        Assert.Null(annaTask.ListId);
    }

    [Fact]
    public async Task Import_Verweise_FehlenderOrdnerWirdKeinOrdnerVorhandeneEigeneListeBleibt()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var ownList = await server.Anna.NewListAsync("Schon da");
        var (list, inFile, inAccount) = (Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7());

        await server.Anna.ImportAsync(ToJson(FileWith(
            Guid.CreateVersion7(),
            lists: [ListEntry(list, "Ohne Ordner", folderId: Guid.CreateVersion7())],
            tasks: [TaskEntry(inFile, list, "In neuer Liste"), TaskEntry(inAccount, ownList.Id, "In eigener Liste")])));

        var imported = await server.Anna.GetApiAsync(ApiClientExtensions.ListUrl(list)).ReadAsync<ListResponse>();
        Assert.Null(imported.FolderId);
        Assert.Equal(list, (await server.Anna.GetApiAsync(ApiClientExtensions.TaskUrl(inFile)).ReadAsync<TaskResponse>()).ListId);
        Assert.Equal(ownList.Id, (await server.Anna.GetApiAsync(ApiClientExtensions.TaskUrl(inAccount)).ReadAsync<TaskResponse>()).ListId);
    }

    [Fact]
    public async Task Import_Abgleich_LiefertDieImportiertenEintraegeAus()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var (folder, list, task) = (Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7());

        await server.Anna.ImportAsync(ToJson(FileWith(
            Guid.CreateVersion7(), [FolderEntry(folder, "Privat")], [ListEntry(list, "Einkauf", folder)], [TaskEntry(task, list, "Milch")])));

        var pull = await server.Anna.PullAsync();
        Assert.Equal("Privat", pull.Field(folder, "name").Text());
        Assert.Equal(folder.ToString(), pull.Field(list, "folderId").Text());
        Assert.Equal("Milch", pull.Field(task, "title").Text());
        Assert.Equal(list.ToString(), pull.Field(task, "listId").Text());
        Assert.Empty((await server.Bert.PullAsync()).Changes);
    }

    [Fact]
    public async Task Import_OhneAnmeldung_LiefertUnauthorized()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        using var anonymous = server.Anonymous();

        var response = await anonymous.ImportRawAsync(ToJson(FileWith(Guid.CreateVersion7())));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static object Comparable(ExportFolder folder) => (folder.Id, folder.Name, folder.SortOrder);

    private static object Comparable(ExportList list) => (list.Id, list.Name, list.FolderId, list.Color, list.Icon, list.SortMode, list.SortOrder);

    private static object Comparable(ExportTask task) =>
        (task.Id, task.ListId, task.Title, task.Note, task.DueDate, task.DueTime, task.ReminderAt, task.Completed, task.SortOrder);

    private static string Without(string json, string property)
    {
        var node = System.Text.Json.Nodes.JsonNode.Parse(json)!.AsObject();
        node.Remove(property);
        return node.ToJsonString();
    }
}
