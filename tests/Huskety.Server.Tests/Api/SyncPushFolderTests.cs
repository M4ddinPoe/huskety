using System.Net;
using Huskety.Contracts;
using static Huskety.Server.Tests.Api.SyncClientExtensions;

namespace Huskety.Server.Tests.Api;

[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class SyncPushFolderTests(PostgresFixture postgres)
{
    private static SyncChange FolderChange(Guid id, string field, object? value, DateTimeOffset? at = null) =>
        Change(SyncKinds.Folder, id, field, value, at ?? T0);

    [Fact]
    public async Task Push_OrdnerNameUndSortierung_LegtDenOrdnerAnUndLiefertIhnPerPull()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var id = Guid.CreateVersion7();

        var response = await server.Anna.PushAsync(
            "geraet-a", FolderChange(id, "name", "Privat"), FolderChange(id, "sortOrder", 7));

        var pull = await server.Anna.PullAsync();
        Assert.All(response.Results, result => Assert.Equal(SyncKinds.Accepted, result.Status));
        Assert.Equal("Privat", pull.Field(id, "name").Text());
        Assert.Equal(7, pull.Field(id, "sortOrder").Value.GetInt64());
    }

    [Fact]
    public async Task Push_OrdnerNameMitAeltererZeit_BleibtBeimNeuerenWert()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var id = Guid.CreateVersion7();

        await server.Anna.PushAsync("geraet-a", FolderChange(id, "name", "Neu", T0.AddHours(2)));
        await server.Anna.PushAsync("geraet-b", FolderChange(id, "name", "Alt", T0.AddHours(1)));

        Assert.Equal("Neu", (await server.Anna.PullAsync()).Field(id, "name").Text());
    }

    [Fact]
    public async Task Push_OrdnerNameVorDem1970_WirdAngewendet()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var id = Guid.CreateVersion7();

        var response = await server.Anna.PushAsync(
            "geraet-a", FolderChange(id, "name", "Alt", new DateTimeOffset(1960, 1, 1, 0, 0, 0, TimeSpan.Zero)));

        Assert.Equal(SyncKinds.Accepted, response.Results.Single().Status);
        Assert.Equal("Alt", (await server.Anna.PullAsync()).Field(id, "name").Text());
    }

    [Fact]
    public async Task Push_OrdnerGeloescht_ErscheintImPapierkorbUndLaesstSichZurueckholen()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var id = Guid.CreateVersion7();
        await server.Anna.PushAsync("geraet-a", FolderChange(id, "name", "Privat"));

        await server.Anna.PushAsync("geraet-a", FolderChange(id, "deleted", true, T0.AddMinutes(1)));
        var trashed = await server.Anna.PullAsync();
        await server.Anna.PushAsync("geraet-a", FolderChange(id, "deleted", false, T0.AddMinutes(2)));
        var restored = await server.Anna.PullAsync();

        Assert.True(trashed.Field(id, "deleted").Value.GetBoolean());
        Assert.False(restored.Field(id, "deleted").Value.GetBoolean());
        Assert.Equal(HttpStatusCode.OK, (await server.Anna.GetApiAsync(ApiClientExtensions.FolderUrl(id))).StatusCode);
    }

    [Theory]
    [InlineData("name", "")]
    [InlineData("name", 5)]
    [InlineData("sortOrder", "x")]
    [InlineData("deleted", "ja")]
    public async Task Push_OrdnerMitUngueltigemWert_WirdAbgelehnt(string field, object value)
    {
        await using var server = await ApiTestServer.StartAsync(postgres);

        var response = await server.Anna.PushAsync("geraet-a", FolderChange(Guid.CreateVersion7(), field, value));

        Assert.Equal(SyncKinds.Rejected, response.Results.Single().Status);
        Assert.Equal("invalidValue", response.Results.Single().Reason);
    }

    [Fact]
    public async Task Push_OrdnerMitUnbekanntemFeld_WirdAbgelehnt()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);

        var response = await server.Anna.PushAsync("geraet-a", FolderChange(Guid.CreateVersion7(), "farbe", "rot"));

        Assert.Equal("unknownField", response.Results.Single().Reason);
    }

    [Fact]
    public async Task Push_AenderungMitLeererEintragsId_WirdMitValidierungsfehlerAbgelehnt()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);

        var response = await server.Anna.PushRawAsync("geraet-a", TaskChange(Guid.Empty, "title", "x"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty((await server.Anna.PullAsync()).Changes);
    }

    [Fact]
    public async Task Push_OrdnerEndgueltigEntfernenOhneGeloescht_WirdAbgelehnt()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var id = Guid.CreateVersion7();
        await server.Anna.PushAsync("geraet-a", FolderChange(id, "name", "Privat"));

        var response = await server.Anna.PushAsync("geraet-a", FolderChange(id, "purged", true));

        Assert.Equal("notDeleted", response.Results.Single().Reason);
    }
}
