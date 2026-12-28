using static Huskety.Server.Tests.Api.SyncClientExtensions;

namespace Huskety.Server.Tests.Api;

/// <summary>Live-Aktualisierung (US-408): Der Server meldet nur "neue Aenderungen bis Nummer X", die App holt sie per Pull.</summary>
[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class EventsApiTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Events_AenderungAufGeraetA_MeldetGeraetBDieNummerZumAbholen()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        await EventStream.WaitUntilListeningAsync(server);
        await using var deviceB = await EventStream.OpenAsync(server.Anna);
        var start = await deviceB.NextAsync();
        var id = Guid.CreateVersion7();

        await server.Anna.PushAsync("geraet-a", TaskChange(id, "title", "Brot"));
        var upTo = await deviceB.NextAsync();

        Assert.Equal("text/event-stream", deviceB.MediaType);
        Assert.Equal(0, start);
        var pull = await server.Anna.PullAsync(start!.Value);
        Assert.Equal(pull.NextCursor, upTo);
        Assert.Equal("Brot", pull.Field(id, "title").Text());
    }

    [Fact]
    public async Task Events_AenderungUeberRest_WirdEbensoGemeldet()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        await EventStream.WaitUntilListeningAsync(server);
        await using var stream = await EventStream.OpenAsync(server.Anna);
        var start = await stream.NextAsync();

        await server.Anna.NewTaskAsync("Milch");
        var upTo = await stream.NextAsync();

        Assert.True(upTo > start);
        Assert.Equal((await server.Anna.PullAsync(start!.Value)).NextCursor, upTo);
    }

    [Fact]
    public async Task Events_AenderungenEinesAnderenKontos_WerdenNichtGemeldet()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        await EventStream.WaitUntilListeningAsync(server);
        await using var bert = await EventStream.OpenAsync(server.Bert);
        var start = await bert.NextAsync();

        // Annas Nummern liegen hoeher als Berts; kaeme eine davon an, staende sie vor Berts eigener Meldung.
        await server.Anna.PushAsync(
            "geraet-a",
            TaskChange(Guid.CreateVersion7(), "title", "A"),
            TaskChange(Guid.CreateVersion7(), "title", "B"),
            TaskChange(Guid.CreateVersion7(), "title", "C"));
        await server.Bert.PushAsync("geraet-b", TaskChange(Guid.CreateVersion7(), "title", "Eigenes"));
        var upTo = await bert.NextAsync();

        Assert.Equal(0, start);
        Assert.Equal((await server.Bert.PullAsync()).NextCursor, upTo);
        Assert.Equal(1, upTo);
    }

    [Fact]
    public async Task Events_ServerNeustart_StromEndetUndDerNeueServerMeldetWeiter()
    {
        var first = await ApiTestServer.StartAsync(postgres);
        var database = first.ConnectionString;
        await EventStream.WaitUntilListeningAsync(first);
        await using var before = await EventStream.OpenAsync(first.Anna);
        await before.NextAsync();
        await first.Anna.PushAsync("geraet-a", TaskChange(Guid.CreateVersion7(), "title", "Vorher"));
        var known = await before.NextAsync();

        await first.DisposeAsync();
        var ended = await before.NextAsync();
        await using var second = await ApiTestServer.StartOnAsync(database);
        await EventStream.WaitUntilListeningAsync(second);
        await using var after = await EventStream.OpenAsync(second.Anna);
        var resumed = await after.NextAsync();
        await second.Anna.PushAsync("geraet-a", TaskChange(Guid.CreateVersion7(), "title", "Nachher"));
        var next = await after.NextAsync();

        Assert.Null(ended);
        Assert.Equal(known, resumed);
        Assert.True(next > resumed);
    }
}
