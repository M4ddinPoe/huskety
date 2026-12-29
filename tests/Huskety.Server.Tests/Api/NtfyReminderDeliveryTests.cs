namespace Huskety.Server.Tests.Api;

/// <summary>Zustellung faelliger Erinnerungen per ntfy: Inhalt, Zeitzone des Kontos und die 1-Stunden-Regel.</summary>
[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class NtfyReminderDeliveryTests(PostgresFixture postgres) : IDisposable
{
    private readonly ReminderTestKit _kit = new();

    public void Dispose() => _kit.Dispose();

    [Fact]
    public async Task Run_FaelligeErinnerungZweiDurchgaenge_SendetGenauEinmalTitelHusketyUndAufgabentitel()
    {
        _kit.Answer(200);
        await using var server = await _kit.StartAsync(postgres);
        await _kit.ConnectAsync(server.Anna, "anna");
        await ReminderTestKit.NewReminderAsync(server.Anna, "Geschenke kaufen", "2026-12-24T13:00");

        await ReminderTestKit.RunAsync(server);
        await ReminderTestKit.RunAsync(server);

        Assert.Equal([("anna", "Huskety", "Geschenke kaufen")], _kit.Sent());
        Assert.Equal(["message", "title", "topic"], _kit.FieldsOfFirst());
    }

    [Fact]
    public async Task Run_TitelVerborgen_SendetNurDenHinweis()
    {
        _kit.Answer(200);
        await using var server = await _kit.StartAsync(postgres);
        await _kit.ConnectAsync(server.Anna, "anna", hideTitle: true);
        await ReminderTestKit.NewReminderAsync(server.Anna, "Geheimes Geschenk", "2026-12-24T13:00");

        await ReminderTestKit.RunAsync(server);

        Assert.Equal([("anna", "Huskety", ReminderTestKit.HiddenText)], _kit.Sent());
    }

    [Fact]
    public async Task Run_NochNichtFaellig_SendetErstAbDerErinnerungszeit()
    {
        _kit.Answer(200);
        await using var server = await _kit.StartAsync(postgres);
        await _kit.ConnectAsync(server.Anna, "anna");
        await ReminderTestKit.NewReminderAsync(server.Anna, "Spaeter", "2026-12-24T13:05");

        await ReminderTestKit.RunAsync(server);
        var before = _kit.Sent().Count;
        _kit.Clock.Advance(TimeSpan.FromMinutes(5));
        await ReminderTestKit.RunAsync(server);

        Assert.Equal(0, before);
        Assert.Single(_kit.Sent());
    }

    [Fact]
    public async Task Run_GleicheUhrzeitInVerschiedenenZeitzonen_SendetJeKontoInDessenZeitzone()
    {
        _kit.Answer(200);
        await using var server = await _kit.StartAsync(postgres);
        await _kit.ConnectAsync(server.Anna, "anna", "Europe/Berlin");
        await _kit.ConnectAsync(server.Bert, "bert", "America/New_York");
        await ReminderTestKit.NewReminderAsync(server.Anna, "Anna", "2026-12-24T12:30");
        await ReminderTestKit.NewReminderAsync(server.Bert, "Bert", "2026-12-24T12:30");

        await ReminderTestKit.RunAsync(server);
        var berlin = _kit.Sent();
        _kit.Clock.Advance(TimeSpan.FromHours(5.5));
        await ReminderTestKit.RunAsync(server);

        Assert.Equal([("anna", "Huskety", "Anna")], berlin);
        Assert.Equal([("anna", "Huskety", "Anna"), ("bert", "Huskety", "Bert")], _kit.Sent());
    }

    [Fact]
    public async Task Run_ErinnerungAelterAlsEineStunde_WirdNichtGesendet()
    {
        _kit.Answer(200);
        await using var server = await _kit.StartAsync(postgres);
        await _kit.ConnectAsync(server.Anna, "anna");
        await ReminderTestKit.NewReminderAsync(server.Anna, "Zu alt", "2026-12-24T11:59");
        await ReminderTestKit.NewReminderAsync(server.Anna, "Gerade noch", "2026-12-24T12:01");

        await ReminderTestKit.RunAsync(server);

        Assert.Equal([("anna", "Huskety", "Gerade noch")], _kit.Sent());
    }

    [Fact]
    public async Task Run_NeustartNachZustellungUndMitAlterErinnerung_SendetNichtsErneutUndNichtsZuAltes()
    {
        _kit.Answer(200);
        await using var first = await _kit.StartAsync(postgres);
        await _kit.ConnectAsync(first.Anna, "anna");
        await ReminderTestKit.NewReminderAsync(first.Anna, "Schon zugestellt", "2026-12-24T13:00");
        await ReminderTestKit.NewReminderAsync(first.Anna, "Waehrend der Pause faellig", "2026-12-24T13:30");
        await ReminderTestKit.RunAsync(first);
        await first.DisposeAsync();

        _kit.Clock.Advance(TimeSpan.FromHours(2));
        await using var restarted = await _kit.RestartAsync(first);
        await ReminderTestKit.RunAsync(restarted);

        Assert.Equal([("anna", "Huskety", "Schon zugestellt")], _kit.Sent());
    }

    [Fact]
    public async Task Run_NeustartKurzNachDerErinnerung_SendetSieNachtraeglich()
    {
        _kit.Answer(200);
        await using var first = await _kit.StartAsync(postgres);
        await _kit.ConnectAsync(first.Anna, "anna");
        await ReminderTestKit.NewReminderAsync(first.Anna, "Nachgeholt", "2026-12-24T13:30");
        await first.DisposeAsync();

        _kit.Clock.Advance(TimeSpan.FromMinutes(50));
        await using var restarted = await _kit.RestartAsync(first);
        await ReminderTestKit.RunAsync(restarted);

        Assert.Equal([("anna", "Huskety", "Nachgeholt")], _kit.Sent());
    }

    [Fact]
    public async Task Run_ErledigtImPapierkorbOderOhneAnbindung_SendetNichts()
    {
        _kit.Answer(200);
        await using var server = await _kit.StartAsync(postgres);
        await _kit.ConnectAsync(server.Anna, "anna");
        var list = await server.Anna.NewListAsync("Geloescht");
        await ReminderTestKit.NewReminderAsync(server.Anna, "Erledigt", "2026-12-24T13:00", completed: true);
        await ReminderTestKit.NewReminderAsync(server.Anna, "In geloeschter Liste", "2026-12-24T13:00", list.Id);
        var deleted = await ReminderTestKit.NewReminderAsync(server.Anna, "Geloescht", "2026-12-24T13:00");
        await server.Anna.DeleteApiAsync(ApiClientExtensions.ListUrl(list.Id));
        await server.Anna.DeleteApiAsync(ApiClientExtensions.TaskUrl(deleted.Id));
        await ReminderTestKit.NewReminderAsync(server.Bert, "Bert ohne ntfy", "2026-12-24T13:00");

        await ReminderTestKit.RunAsync(server);

        Assert.Empty(_kit.Sent());
    }
}
