using Huskety.Contracts;
using static Huskety.Server.Tests.Api.SyncClientExtensions;

namespace Huskety.Server.Tests.Api;

[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class SyncPushReferenceTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Push_AufgabeMitListeDesselbenKontos_WirdAngewendet()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var list = await server.Anna.NewListAsync("Einkauf");
        var id = Guid.CreateVersion7();

        var result = await server.Anna.PushAsync("geraet-a", TaskChange(id, "listId", list.Id));

        Assert.Equal(SyncKinds.Accepted, result.Results.Single().Status);
        Assert.Equal(list.Id, (await server.Anna.GetApiAsync(ApiClientExtensions.TaskUrl(id)).ReadAsync<TaskResponse>()).ListId);
    }

    [Fact]
    public async Task Push_AufgabeMitListeAusDerselbenSendung_WirdAngewendet()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var list = Guid.CreateVersion7();
        var id = Guid.CreateVersion7();

        var result = await server.Anna.PushAsync(
            "geraet-a", Change(SyncKinds.List, list, "name", "Neu", T0), TaskChange(id, "listId", list));

        Assert.All(result.Results, item => Assert.Equal(SyncKinds.Accepted, item.Status));
    }

    [Fact]
    public async Task Push_AufgabeMitListeSpaeterInDerSendung_WirdAbgelehnt()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var list = Guid.CreateVersion7();

        var result = await server.Anna.PushAsync(
            "geraet-a", TaskChange(Guid.CreateVersion7(), "listId", list), Change(SyncKinds.List, list, "name", "Neu", T0));

        Assert.Equal(["unknownReference", null], result.Results.Select(item => item.Reason));
    }

    [Fact]
    public async Task Push_AufgabeMitGeloeschterListe_WirdAngewendet()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var list = await server.Anna.NewListAsync("Alt");
        await server.Anna.DeleteApiAsync(ApiClientExtensions.ListUrl(list.Id));

        var result = await server.Anna.PushAsync("geraet-a", TaskChange(Guid.CreateVersion7(), "listId", list.Id));

        Assert.Equal(SyncKinds.Accepted, result.Results.Single().Status);
    }

    [Fact]
    public async Task Push_AufgabeMitFremderOderUnbekannterListe_WirdAbgelehntUndNichtGespeichert()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var foreign = await server.Bert.NewListAsync("Berts Liste");
        var id = Guid.CreateVersion7();

        var result = await server.Anna.PushAsync(
            "geraet-a",
            TaskChange(id, "listId", foreign.Id),
            TaskChange(id, "listId", Guid.CreateVersion7()),
            TaskChange(id, "listId", Guid.Empty),
            TaskChange(id, "listId", null));

        Assert.Equal(
            ["unknownReference", "unknownReference", "unknownReference", null], result.Results.Select(item => item.Reason));
        Assert.Null((await server.Anna.GetApiAsync(ApiClientExtensions.TaskUrl(id)).ReadAsync<TaskResponse>()).ListId);
    }

    [Fact]
    public async Task Push_ListeMitFremdemOderUnbekanntemOrdner_WirdAbgelehnt()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var foreign = await server.Bert.NewFolderAsync("Berts Ordner");
        var own = await server.Anna.NewFolderAsync("Annas Ordner");
        var id = Guid.CreateVersion7();

        var result = await server.Anna.PushAsync(
            "geraet-a",
            Change(SyncKinds.List, id, "folderId", foreign.Id, T0),
            Change(SyncKinds.List, id, "folderId", Guid.Empty, T0),
            Change(SyncKinds.List, id, "folderId", own.Id, T0));

        Assert.Equal(["unknownReference", "unknownReference", null], result.Results.Select(item => item.Reason));
        Assert.Equal(own.Id, (await server.Anna.GetApiAsync(ApiClientExtensions.ListUrl(id)).ReadAsync<ListResponse>()).FolderId);
    }
}
