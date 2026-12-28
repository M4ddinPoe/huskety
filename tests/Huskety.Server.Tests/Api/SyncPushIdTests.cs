using System.Net;
using Huskety.Contracts;
using static Huskety.Server.Tests.Api.SyncClientExtensions;

namespace Huskety.Server.Tests.Api;

[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class SyncPushIdTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Push_IdEinesOrdnersAlsAufgabe_WirdAlsIdTakenAbgelehnt()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var folder = await server.Anna.NewFolderAsync("Ordner");

        var response = await server.Anna.PushAsync("geraet-a", TaskChange(folder.Id, "title", "Aufgabe"));

        Assert.Equal("idTaken", response.Results.Single().Reason);
        Assert.Equal(HttpStatusCode.NotFound, (await server.Anna.GetApiAsync(ApiClientExtensions.TaskUrl(folder.Id))).StatusCode);
    }

    [Fact]
    public async Task Push_DieselbeIdAlsOrdnerUndAufgabeInEinerSendung_NimmtNurDieErsteArtAn()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var id = Guid.CreateVersion7();

        var response = await server.Anna.PushAsync(
            "geraet-a", Change(SyncKinds.Folder, id, "name", "Ordner", T0), TaskChange(id, "title", "Aufgabe"));

        Assert.Equal([SyncKinds.Accepted, SyncKinds.Rejected], response.Results.Select(result => result.Status));
        Assert.Equal("idTaken", response.Results[1].Reason);
    }

    [Fact]
    public async Task Push_EntfernenUndDanachAnlegenDerselbenUnbekanntenId_LehntDasAnlegenAb()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var id = Guid.CreateVersion7();

        var response = await server.Anna.PushAsync(
            "geraet-a", TaskChange(id, "purged", true), Change(SyncKinds.List, id, "name", "Liste", T0));

        Assert.Equal([SyncKinds.Accepted, SyncKinds.Rejected], response.Results.Select(result => result.Status));
        Assert.Equal("idTaken", response.Results[1].Reason);
        Assert.Equal([(id, "purged")], (await server.Anna.PullAsync()).Changes.Select(change => (change.Id, change.Field)));
    }

    [Fact]
    public async Task Push_EntfernenDerselbenUnbekanntenIdAlsAufgabeUndOrdner_LehntDieZweiteArtAbOhneFehler()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var id = Guid.CreateVersion7();

        var response = await server.Anna.PushAsync(
            "geraet-a", TaskChange(id, "purged", true), Change(SyncKinds.Folder, id, "purged", true, T0));

        Assert.Equal([SyncKinds.Accepted, SyncKinds.Rejected], response.Results.Select(result => result.Status));
        Assert.Equal("idTaken", response.Results[1].Reason);
    }

    [Fact]
    public async Task Push_EndgueltigEntfernenMitIdEinesOrdners_WirdAbgelehntUndLegtKeineLoeschspurAn()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var folder = await server.Anna.NewFolderAsync("Ordner");

        var response = await server.Anna.PushAsync("geraet-a", TaskChange(folder.Id, "purged", true));

        Assert.Equal("idTaken", response.Results.Single().Reason);
        Assert.DoesNotContain("purged", (await server.Anna.PullAsync()).Changes.Select(change => change.Field));
    }

    [Fact]
    public async Task Push_EndgueltigEntfernenEinerUnbekanntenId_LegtEineLoeschspurAnUndLehntSpaetereAenderungenMitPurgedAb()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var id = Guid.CreateVersion7();

        var purge = await server.Anna.PushAsync("geraet-a", TaskChange(id, "purged", true));
        var late = await server.Anna.PushAsync("geraet-b", TaskChange(id, "title", "Spaet", T0.AddDays(1)));

        var pull = await server.Anna.PullAsync();
        Assert.Equal(SyncKinds.Accepted, purge.Results.Single().Status);
        Assert.Equal(SyncKinds.Rejected, late.Results.Single().Status);
        Assert.Equal("purged", late.Results.Single().Reason);
        Assert.Equal([(id, "purged")], pull.Changes.Select(change => (change.Id, change.Field)));
        Assert.Equal(HttpStatusCode.NotFound, (await server.Anna.GetApiAsync(ApiClientExtensions.TaskUrl(id))).StatusCode);
    }
}
