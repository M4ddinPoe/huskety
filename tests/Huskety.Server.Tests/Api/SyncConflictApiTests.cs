using System.Net;
using Huskety.Contracts;
using static Huskety.Server.Tests.Api.SyncClientExtensions;

namespace Huskety.Server.Tests.Api;

[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class SyncConflictApiTests(PostgresFixture postgres)
{
    private static readonly FixedTimeProvider _clock = new();

    [Fact]
    public async Task Push_ZeitstempelMehrAls5MinutenInDerZukunft_WirdAufServerzeitBegrenztUndGemeldet()
    {
        await using var server = await ApiTestServer.StartAsync(postgres, _clock);
        var id = Guid.CreateVersion7();

        var response = await server.Anna.PushAsync("geraet-a", TaskChange(id, "title", "Zukunft", T0.AddMinutes(6)));

        Assert.Equal(T0, response.Results.Single().ChangedAt);
        Assert.Equal(T0, (await server.Anna.PullAsync()).Field(id, "title").ChangedAt);
    }

    [Fact]
    public async Task Push_WiederholungEinerBegrenztenAenderung_MeldetDenBegrenztenZeitstempelErneut()
    {
        await using var server = await ApiTestServer.StartAsync(postgres, _clock);
        var id = Guid.CreateVersion7();
        var changeId = Guid.CreateVersion7();
        var change = TaskChange(id, "title", "Zukunft", T0.AddDays(2), changeId);

        await server.Anna.PushAsync("geraet-a", change);
        var repeated = await server.Anna.PushAsync("geraet-a", change);

        Assert.Equal(SyncKinds.Accepted, repeated.Results.Single().Status);
        Assert.Equal(T0, repeated.Results.Single().ChangedAt);
    }

    [Fact]
    public async Task Push_ZeitstempelInnerhalbVon5Minuten_BleibtUnveraendertUndOhneChangedAtInDerAntwort()
    {
        await using var server = await ApiTestServer.StartAsync(postgres, _clock);
        var id = Guid.CreateVersion7();

        var response = await server.Anna.PushAsync("geraet-a", TaskChange(id, "title", "Knapp", T0.AddMinutes(4)));

        Assert.Null(response.Results.Single().ChangedAt);
        Assert.Equal(T0.AddMinutes(4), (await server.Anna.PullAsync()).Field(id, "title").ChangedAt);
    }

    [Fact]
    public async Task Push_VorgehendeUhrAufEinemGeraet_UeberstimmtSpaetereAenderungAndererGeraeteNicht()
    {
        await using var server = await ApiTestServer.StartAsync(postgres, _clock);
        var id = Guid.CreateVersion7();
        await server.Anna.PushAsync("geraet-a", TaskChange(id, "title", "Vorgehende Uhr", T0.AddDays(2)));

        await server.Anna.PushAsync("geraet-b", TaskChange(id, "title", "Richtige Uhr", T0.AddMinutes(1)));

        Assert.Equal("Richtige Uhr", (await server.Anna.PullAsync()).Field(id, "title").Text());
    }

    [Fact]
    public async Task Push_BegrenzteAenderungGegenZukunftsstempelInnerhalbDerToleranz_GewinntAufDemServerWieLokal()
    {
        await using var server = await ApiTestServer.StartAsync(postgres, _clock);
        var id = Guid.CreateVersion7();
        await server.Anna.PushAsync("geraet-a", TaskChange(id, "title", "A", T0.AddMinutes(3)));

        var response = await server.Anna.PushAsync("geraet-b", TaskChange(id, "title", "B", T0.AddDays(3)));

        var stamp = (await server.Anna.PullAsync()).Field(id, "title");
        Assert.Equal("B", stamp.Text());
        Assert.True(stamp.ChangedAt > T0.AddMinutes(3));
        Assert.Equal(stamp.ChangedAt, response.Results.Single().ChangedAt);
    }

    [Fact]
    public async Task Push_EndgueltigEntfernenEinerListe_EntferntIhreAufgabenMitUndLegtLoeschmarkierungenAn()
    {
        await using var server = await ApiTestServer.StartAsync(postgres, _clock);
        var list = await server.Anna.NewListAsync("Liste");
        var task = await server.Anna.NewTaskAsync("Aufgabe", list.Id);
        await server.Anna.DeleteApiAsync(ApiClientExtensions.ListUrl(list.Id));

        var response = await server.Anna.PushAsync("geraet-a", Change(SyncKinds.List, list.Id, "purged", true, T0));

        Assert.Equal(SyncKinds.Accepted, response.Results.Single().Status);
        var pull = await server.Anna.PullAsync();
        Assert.Equal("purged", pull.Field(task.Id, "purged").Field);
        Assert.Equal("purged", pull.Field(list.Id, "purged").Field);
        var late = await server.Anna.PushAsync("geraet-a", TaskChange(task.Id, "title", "Spaet", T0));
        Assert.Equal("purged", late.Results.Single().Reason);
    }

    [Fact]
    public async Task Push_AenderungNachDemLoeschen_BleibtGeloeschtUndIstNachDemWiederherstellenSichtbar()
    {
        await using var server = await ApiTestServer.StartAsync(postgres, _clock);
        var id = Guid.CreateVersion7();
        await server.Anna.PushAsync("geraet-a", TaskChange(id, "title", "Alt", T0), TaskChange(id, "deleted", true, T0.AddMinutes(1)));

        await server.Anna.PushAsync("geraet-b", TaskChange(id, "title", "Neu", T0.AddMinutes(2)));

        Assert.Equal(HttpStatusCode.NotFound, (await server.Anna.GetApiAsync(ApiClientExtensions.TaskUrl(id))).StatusCode);
        await server.Anna.PostEmptyAsync(ApiClientExtensions.TaskUrl(id) + "/restore");
        var restored = await server.Anna.GetApiAsync(ApiClientExtensions.TaskUrl(id)).ReadAsync<TaskResponse>();
        Assert.Equal("Neu", restored.Title);
    }

    [Fact]
    public async Task Delete_ListeMitAufgaben_SchreibtNichtsInDieAufgabenUndBlendetSieAus()
    {
        await using var server = await ApiTestServer.StartAsync(postgres, _clock);
        var list = await server.Anna.NewListAsync("Liste");
        var task = await server.Anna.NewTaskAsync("Aufgabe", list.Id);
        var before = (await server.Anna.PullAsync()).Field(task.Id, "deleted");

        await server.Anna.DeleteApiAsync(ApiClientExtensions.ListUrl(list.Id));

        var after = (await server.Anna.PullAsync()).Changes.Where(change => change.Id == task.Id && change.Field == "deleted").ToList();
        Assert.All(after, change => Assert.Equal(before.ChangedAt, change.ChangedAt));
        Assert.Equal(HttpStatusCode.NotFound, (await server.Anna.GetApiAsync(ApiClientExtensions.TaskUrl(task.Id))).StatusCode);
        var page = await server.Anna.GetApiAsync(ApiRoutes.Tasks).ReadAsync<Page<TaskResponse>>();
        Assert.DoesNotContain(page.Items, item => item.Id == task.Id);
    }

    [Fact]
    public async Task Restore_GeloeschteListe_BringtIhreAufgabenVonSelbstZurueck()
    {
        await using var server = await ApiTestServer.StartAsync(postgres, _clock);
        var list = await server.Anna.NewListAsync("Liste");
        var task = await server.Anna.NewTaskAsync("Aufgabe", list.Id);
        await server.Anna.DeleteApiAsync(ApiClientExtensions.ListUrl(list.Id));

        await server.Anna.PostEmptyAsync(ApiClientExtensions.ListUrl(list.Id) + "/restore");

        Assert.Equal(HttpStatusCode.OK, (await server.Anna.GetApiAsync(ApiClientExtensions.TaskUrl(task.Id))).StatusCode);
    }

    [Fact]
    public async Task Get_AufgabeInListeEinesAnderenNutzers_ErgibtNotFound()
    {
        await using var server = await ApiTestServer.StartAsync(postgres, _clock);
        var list = await server.Anna.NewListAsync("Liste");
        var task = await server.Anna.NewTaskAsync("Aufgabe", list.Id);

        Assert.Equal(HttpStatusCode.NotFound, (await server.Bert.GetApiAsync(ApiClientExtensions.TaskUrl(task.Id))).StatusCode);
    }
}
