using System.Net;
using Huskety.Contracts;
using static Huskety.Server.Tests.Api.SyncClientExtensions;

namespace Huskety.Server.Tests.Api;

[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class SyncPushApiTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Push_FelderInMehrerenPaketen_LegtDieAufgabeAnUndErgaenztSie()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var id = Guid.CreateVersion7();

        await server.Anna.PushAsync("geraet-a", TaskChange(id, "dueTime", "09:00"));
        var second = await server.Anna.PushAsync(
            "geraet-a", TaskChange(id, "title", "Brot kaufen"), TaskChange(id, "dueDate", "2026-12-25"));

        var task = await server.Anna.GetApiAsync(ApiClientExtensions.TaskUrl(id)).ReadAsync<TaskResponse>();
        Assert.All(second.Results, result => Assert.Equal(SyncKinds.Accepted, result.Status));
        Assert.Equal(("Brot kaufen", "2026-12-25", "09:00"), (task.Title, task.DueDate, task.DueTime));
    }

    [Fact]
    public async Task Push_DieselbeSendungNachAbbruchVorDerBestaetigung_WirdIgnoriertUndBestaetigt()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var id = Guid.CreateVersion7();
        var package = new[] { TaskChange(id, "title", "Einmal"), TaskChange(id, "note", "Text") };
        await server.Anna.PushAsync("geraet-a", package);
        var before = await server.Anna.PullAsync();

        var again = await server.Anna.PushAsync("geraet-a", package);
        var after = await server.Anna.PullAsync();

        Assert.All(again.Results, result => Assert.Equal(SyncKinds.Accepted, result.Status));
        Assert.Equal(before.NextCursor, after.NextCursor);
        Assert.Single((await server.Anna.GetApiAsync(ApiRoutes.Tasks).ReadAsync<Page<TaskResponse>>()).Items);
    }

    [Fact]
    public async Task Push_GleicheAenderungsIdMitAnderemWert_UebernimmtDenWertNichtNeu()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var id = Guid.CreateVersion7();
        var changeId = Guid.NewGuid();
        await server.Anna.PushAsync("geraet-a", TaskChange(id, "title", "Erst", changeId: changeId));

        await server.Anna.PushAsync("geraet-a", TaskChange(id, "title", "Zweit", T0.AddMinutes(1), changeId));

        Assert.Equal("Erst", (await server.Anna.PullAsync()).Field(id, "title").Text());
    }

    [Fact]
    public async Task Push_AeltereAenderung_UeberschreibtNeuereNicht()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var id = Guid.CreateVersion7();

        await server.Anna.PushAsync("geraet-a", TaskChange(id, "title", "Neu", T0.AddMinutes(5)));
        await server.Anna.PushAsync("geraet-b", TaskChange(id, "title", "Alt", T0));

        var title = (await server.Anna.PullAsync()).Field(id, "title");
        Assert.Equal(("Neu", "geraet-a"), (title.Text(), title.Device));
    }

    [Theory]
    [InlineData("geraet-a", "geraet-b")]
    [InlineData("geraet-b", "geraet-a")]
    public async Task Push_GleicherZeitstempel_GewinntDieGroessereGeraeteId(string first, string second)
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var id = Guid.CreateVersion7();

        await server.Anna.PushAsync(first, TaskChange(id, "title", first));
        await server.Anna.PushAsync(second, TaskChange(id, "title", second));

        Assert.Equal("geraet-b", (await server.Anna.PullAsync()).Field(id, "title").Text());
    }

    [Fact]
    public async Task Push_UngueltigeAenderungen_LehntNurDieseAbUndNimmtDieAnderenAn()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var id = Guid.CreateVersion7();

        var response = await server.Anna.PushAsync(
            "geraet-a",
            Change("kaese", id, "title", "x", T0),
            TaskChange(id, "gibtEsNicht", "x"),
            TaskChange(id, "title", new string('x', 501)),
            TaskChange(id, "dueDate", "morgen"),
            TaskChange(id, "title", "Gut"));

        Assert.Equal(
            [
                (SyncKinds.Rejected, "unknownKind"),
                (SyncKinds.Rejected, "unknownField"),
                (SyncKinds.Rejected, "invalidValue"),
                (SyncKinds.Rejected, "invalidValue"),
                (SyncKinds.Accepted, null),
            ],
            response.Results.Select(result => (result.Status, result.Reason)));
        Assert.Equal("Gut", (await server.Anna.GetApiAsync(ApiClientExtensions.TaskUrl(id)).ReadAsync<TaskResponse>()).Title);
    }

    [Fact]
    public async Task Push_MehrAls500Aenderungen_LiefertValidierungsfehlerUndSpeichertNichts()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var changes = Enumerable.Range(0, 501).Select(_ => TaskChange(Guid.CreateVersion7(), "title", "x")).ToArray();

        var response = await server.Anna.PushRawAsync("geraet-a", changes);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty((await server.Anna.GetApiAsync(ApiRoutes.Tasks).ReadAsync<Page<TaskResponse>>()).Items);
    }

    [Fact]
    public async Task Push_AenderungOhneChangeIdOderZeitstempel_LiefertValidierungsfehler()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var id = Guid.CreateVersion7();

        var noChangeId = await server.Anna.PushRawAsync("geraet-a", TaskChange(id, "title", "x", changeId: Guid.Empty));
        var noTime = await server.Anna.PushRawAsync("geraet-a", TaskChange(id, "title", "x", default(DateTimeOffset)));

        Assert.Equal(HttpStatusCode.BadRequest, noChangeId.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, noTime.StatusCode);
    }

    [Fact]
    public async Task Push_ZeitstempelAnDenGrenzen_LiefertValidierungsfehlerStattServerfehler()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var id = Guid.CreateVersion7();
        var offset = TimeSpan.FromHours(5);

        var min = await server.Anna.PushRawAsync("geraet-a", TaskChange(id, "title", "x", new DateTimeOffset(DateTime.MinValue.Ticks + offset.Ticks, offset)));
        var max = await server.Anna.PushRawAsync("geraet-a", TaskChange(id, "title", "x", DateTimeOffset.MaxValue));

        Assert.Equal(HttpStatusCode.BadRequest, min.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, max.StatusCode);
    }

    [Fact]
    public async Task Push_NullAlsAenderung_LiefertValidierungsfehlerStattServerfehler()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        using var body = new StringContent("{\"deviceId\":\"x\",\"changes\":[null]}", System.Text.Encoding.UTF8, "application/json");

        var response = await server.Anna.PostAsync(ApiRoutes.SyncPush, body, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Push_ListeMitSortMode_WirdUeberRestGeliefertUndUngueltigeWerteAbgelehnt()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var id = Guid.CreateVersion7();

        var result = await server.Anna.PushAsync(
            "geraet-a",
            Change(SyncKinds.List, id, "name", "Einkauf", T0),
            Change(SyncKinds.List, id, "sortMode", "due", T0),
            Change(SyncKinds.List, id, "sortMode", "zufall", T0));

        var list = await server.Anna.GetApiAsync(ApiClientExtensions.ListUrl(id)).ReadAsync<ListResponse>();
        Assert.Equal(["accepted", "accepted", "rejected"], result.Results.Select(item => item.Status));
        Assert.Equal(("Einkauf", "due"), (list.Name, list.SortMode));
    }

    [Fact]
    public async Task Push_FremdeId_WirdAlsIdTakenAbgelehntUndLaesstDenEigentuemerUnberuehrt()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var task = await server.Anna.NewTaskAsync("Annas Aufgabe");

        var response = await server.Bert.PushAsync("geraet-b", TaskChange(task.Id, "title", "Fremd", T0.AddDays(30)));

        Assert.Equal("idTaken", response.Results.Single().Reason);
        Assert.Equal("Annas Aufgabe", (await server.Anna.GetApiAsync(ApiClientExtensions.TaskUrl(task.Id)).ReadAsync<TaskResponse>()).Title);
        Assert.Empty((await server.Bert.PullAsync()).Changes);
    }

    [Fact]
    public async Task Push_EndgueltigEntfernen_LoeschtSofortUndLehntSpaetereAenderungenMitPurgedAb()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var id = Guid.CreateVersion7();
        await server.Anna.PushAsync("geraet-a", TaskChange(id, "title", "Weg"), TaskChange(id, "deleted", true, T0.AddMinutes(1)));

        var purge = await server.Anna.PushAsync("geraet-a", TaskChange(id, "purged", true, T0.AddMinutes(2)));
        var late = await server.Anna.PushAsync("geraet-b", TaskChange(id, "title", "Zurueck", T0.AddDays(1)));

        var pull = await server.Anna.PullAsync();
        Assert.Equal(SyncKinds.Accepted, purge.Results.Single().Status);
        Assert.Equal(SyncKinds.Rejected, late.Results.Single().Status);
        Assert.Equal("purged", late.Results.Single().Reason);
        Assert.Equal(["purged"], pull.Changes.Select(change => change.Field));
        Assert.Equal(HttpStatusCode.NotFound, (await server.Anna.GetApiAsync(ApiClientExtensions.TaskUrl(id))).StatusCode);
    }

    [Fact]
    public async Task Push_EndgueltigEntfernenOhneLoeschmarkierung_WirdAbgelehntUndBehaeltDieAufgabe()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var task = await server.Anna.NewTaskAsync("Bleibt");

        var response = await server.Anna.PushAsync("geraet-a", TaskChange(task.Id, "purged", true));

        Assert.Equal("notDeleted", response.Results.Single().Reason);
        Assert.Equal(HttpStatusCode.OK, (await server.Anna.GetApiAsync(ApiClientExtensions.TaskUrl(task.Id))).StatusCode);
    }

    [Fact]
    public async Task Push_GeloeschteAufgabe_BleibtImPapierkorbUndWirdAbgeglichen()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var id = Guid.CreateVersion7();

        await server.Anna.PushAsync("geraet-a", TaskChange(id, "title", "Alt"), TaskChange(id, "deleted", true, T0.AddMinutes(1)));

        var pull = await server.Anna.PullAsync();
        Assert.True(pull.Field(id, "deleted").Value.GetBoolean());
        Assert.Empty((await server.Anna.GetApiAsync(ApiRoutes.Tasks).ReadAsync<Page<TaskResponse>>()).Items);
    }
}
