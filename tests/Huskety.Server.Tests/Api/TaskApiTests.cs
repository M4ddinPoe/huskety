using System.Net;
using System.Net.Http.Json;
using Huskety.Contracts;

namespace Huskety.Server.Tests.Api;

[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class TaskApiTests(PostgresFixture postgres)
{
    private static readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Post_AufgabeMitAllenFeldern_WirdMitFormatenZurueckgegeben()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var list = await server.Anna.NewListAsync("Liste");
        var id = Guid.NewGuid();
        var request = new CreateTaskRequest(id, list.Id, " Milch ", "Notiz", "2026-12-24", "09:30", "2026-12-24T09:00", true, 3);

        var response = await server.Anna.PostAsJsonAsync(ApiRoutes.Tasks, request, _ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var task = await response.ReadAsync<TaskResponse>();
        Assert.Equal(id, task.Id);
        Assert.Equal(list.Id, task.ListId);
        Assert.Equal(("Milch", "Notiz", "2026-12-24", "09:30", "2026-12-24T09:00"), (task.Title, task.Note, task.DueDate, task.DueTime, task.ReminderAt));
        Assert.True(task.Completed);
        Assert.Equal(3, task.SortOrder);
    }

    [Fact]
    public async Task Post_OhneListe_LiegtImEingang()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);

        var task = await server.Anna.NewTaskAsync("Eingang");

        Assert.Null(task.ListId);
        Assert.Equal(ApiClientExtensions.TaskUrl(task.Id), $"{ApiRoutes.Tasks}/{task.Id}");
    }

    [Theory]
    [InlineData("""{"title":"x","dueDate":"24.12.2026"}""", "dueDate")]
    [InlineData("""{"title":"x","dueDate":"2026-12-24","dueTime":"9 Uhr"}""", "dueTime")]
    [InlineData("""{"title":"x","reminderAt":"2026-12-24 09:00"}""", "reminderAt")]
    [InlineData("""{"title":"x","dueTime":"09:00"}""", "dueTime")]
    [InlineData("""{"title":""}""", "title")]
    [InlineData("""{"note":"nur Notiz"}""", "title")]
    public async Task Post_UngueltigeFelder_LiefertFehlerFuerDasFeld(string json, string field)
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        using var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

        var response = await server.Anna.PostAsync(ApiRoutes.Tasks, content, _ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains($"\"{field}\"", await response.Content.ReadAsStringAsync(_ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Post_UnbekanntesFeld_LiefertBadRequestUndLegtNichtsAn()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        using var content = new StringContent("""{"title":"x","sortOrdr":3}""", System.Text.Encoding.UTF8, "application/json");

        var response = await server.Anna.PostAsync(ApiRoutes.Tasks, content, _ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var page = await server.Anna.GetApiAsync(ApiRoutes.Tasks).ReadAsync<Page<TaskResponse>>();
        Assert.Empty(page.Items);
    }

    [Fact]
    public async Task Post_TitelUndNotizUeberGrenzen_LiefertBadRequest()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var tooLongTitle = new CreateTaskRequest(null, null, new string('t', 501), null, null, null, null, null, null);
        var tooLongNote = new CreateTaskRequest(null, null, "ok", new string('n', 20_001), null, null, null, null, null);
        var maximal = new CreateTaskRequest(null, null, new string('t', 500), new string('n', 20_000), null, null, null, null, null);

        Assert.Equal(HttpStatusCode.BadRequest, (await server.Anna.PostAsJsonAsync(ApiRoutes.Tasks, tooLongTitle, _ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await server.Anna.PostAsJsonAsync(ApiRoutes.Tasks, tooLongNote, _ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await server.Anna.PostAsJsonAsync(ApiRoutes.Tasks, maximal, _ct)).StatusCode);
    }

    [Fact]
    public async Task Patch_Aufgabe_AendertNurGesendeteFelderUndLeertMitNull()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var request = new CreateTaskRequest(null, null, "Titel", "Notiz", "2026-12-24", "09:30", null, null, null);
        var task = await server.Anna.PostAsJsonAsync(ApiRoutes.Tasks, request, _ct).ReadAsync<TaskResponse>();

        var patched = await server.Anna.PatchJsonAsync(
            ApiClientExtensions.TaskUrl(task.Id), """{"note":null,"completed":true}""").ReadAsync<TaskResponse>();

        Assert.Null(patched.Note);
        Assert.True(patched.Completed);
        Assert.Equal(("Titel", "2026-12-24", "09:30"), (patched.Title, patched.DueDate, patched.DueTime));
    }

    [Fact]
    public async Task Patch_DatumLeeren_LeertAuchDieUhrzeit()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var request = new CreateTaskRequest(null, null, "Titel", null, "2026-12-24", "09:30", null, null, null);
        var task = await server.Anna.PostAsJsonAsync(ApiRoutes.Tasks, request, _ct).ReadAsync<TaskResponse>();

        var patched = await server.Anna.PatchJsonAsync(ApiClientExtensions.TaskUrl(task.Id), """{"dueDate":null}""").ReadAsync<TaskResponse>();

        Assert.Equal((null, null), (patched.DueDate, patched.DueTime));
    }

    [Theory]
    [InlineData("""{"title":null}""")]
    [InlineData("""{"completed":null}""")]
    [InlineData("""{"sortOrder":"eins"}""")]
    [InlineData("""{"listId":"00000000-0000-0000-0000-000000000001"}""")]
    [InlineData("""{"id":"00000000-0000-0000-0000-000000000001"}""")]
    [InlineData("""{"dueTime":"10:00"}""")]
    public async Task Patch_Aufgabe_UngueltigeAenderung_LiefertBadRequestUndAendertNichts(string json)
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var task = await server.Anna.NewTaskAsync("Titel");

        var response = await server.Anna.PatchJsonAsync(ApiClientExtensions.TaskUrl(task.Id), json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ProblemTypes.Validation, await response.ProblemTypeAsync());
        Assert.Equal(task, await server.Anna.GetApiAsync(ApiClientExtensions.TaskUrl(task.Id)).ReadAsync<TaskResponse>());
    }

    [Fact]
    public async Task Delete_Aufgabe_LandetImPapierkorbUndRestoreHolltSieZurueck()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var task = await server.Anna.NewTaskAsync("Weg");
        var url = ApiClientExtensions.TaskUrl(task.Id);

        Assert.Equal(HttpStatusCode.NoContent, (await server.Anna.DeleteApiAsync(url)).StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await server.Anna.GetApiAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await server.Anna.PatchJsonAsync(url, """{"title":"x"}""")).StatusCode);
        Assert.Empty((await server.Anna.GetApiAsync(ApiRoutes.Tasks).ReadAsync<Page<TaskResponse>>()).Items);
        Assert.Equal("Weg", (await server.Anna.PostEmptyAsync(url + "/restore").ReadAsync<TaskResponse>()).Title);
        Assert.Single((await server.Anna.GetApiAsync(ApiRoutes.Tasks).ReadAsync<Page<TaskResponse>>()).Items);
    }

    [Fact]
    public async Task Restore_AufgabeDerenListeFehlt_KommtInDenEingang()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var list = await server.Anna.NewListAsync("Liste");
        var task = await server.Anna.NewTaskAsync("Aufgabe", list.Id);
        await server.Anna.DeleteApiAsync(ApiClientExtensions.TaskUrl(task.Id));
        await server.Anna.DeleteApiAsync(ApiClientExtensions.ListUrl(list.Id));

        var restored = await server.Anna.PostEmptyAsync(ApiClientExtensions.TaskUrl(task.Id) + "/restore").ReadAsync<TaskResponse>();

        Assert.Null(restored.ListId);
    }
}
