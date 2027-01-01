using System.Globalization;
using Huskety.Contracts;
using Huskety.Server.Api.Composition;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Huskety.Server.Tests.Api;

/// <summary>Wiederholungen nach Fehlern, mehrere Instanzen auf derselben Datenbank und der Hintergrunddienst.</summary>
[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class NtfyReminderRetryTests(PostgresFixture postgres) : IDisposable
{
    private readonly ReminderTestKit _kit = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _kit.Dispose();

    [Fact]
    public async Task Run_NtfyFehler_DreiWeitereVersucheInZehnMinutenDanachLastError()
    {
        _kit.Answer(500);
        await using var server = await _kit.StartAsync(postgres);
        await _kit.ConnectAsync(server.Anna, "anna");
        await ReminderTestKit.NewReminderAsync(server.Anna, "Klappt nicht", "2026-12-24T13:00");
        var counts = new List<int>();
        var errors = new List<string?>();

        foreach (var wait in new[] { 0, 0, 2, 3, 4, 30 })
        {
            _kit.Clock.Advance(TimeSpan.FromMinutes(wait));
            await ReminderTestKit.RunAsync(server);
            counts.Add(_kit.Sent().Count);
            errors.Add(await ReminderTestKit.LastErrorAsync(server.Anna));
        }

        Assert.Equal([1, 1, 2, 3, 4, 4], counts);
        Assert.Equal([null, null, null, null, ProblemTypes.NtfyUnreachable, ProblemTypes.NtfyUnreachable], errors);
    }

    [Fact]
    public async Task Run_NtfyLehntTokenAb_SetztNachDemLetztenVersuchNtfyUnauthorized()
    {
        _kit.Answer(401);
        await using var server = await _kit.StartAsync(postgres);
        await _kit.ConnectAsync(server.Anna, "anna");
        await ReminderTestKit.NewReminderAsync(server.Anna, "Ohne Recht", "2026-12-24T13:00");

        foreach (var wait in new[] { 0, 2, 3, 4 })
        {
            _kit.Clock.Advance(TimeSpan.FromMinutes(wait));
            await ReminderTestKit.RunAsync(server);
        }

        Assert.Equal(4, _kit.Sent().Count);
        Assert.Equal(ProblemTypes.NtfyUnauthorized, await ReminderTestKit.LastErrorAsync(server.Anna));
    }

    [Fact]
    public async Task Run_ErfolgNachFrueheremFehler_LoeschtLastError()
    {
        _kit.Answer(500);
        await using var server = await _kit.StartAsync(postgres);
        await _kit.ConnectAsync(server.Anna, "anna");
        await server.Anna.PostEmptyAsync(ApiRoutes.AccountNtfyTest);
        var before = await ReminderTestKit.LastErrorAsync(server.Anna);
        _kit.Answer(200);
        await ReminderTestKit.NewReminderAsync(server.Anna, "Klappt", "2026-12-24T13:00");

        await ReminderTestKit.RunAsync(server);

        Assert.Equal(ProblemTypes.NtfyUnreachable, before);
        Assert.Null(await ReminderTestKit.LastErrorAsync(server.Anna));
    }

    [Fact]
    public async Task Run_ZweiInstanzenGleichzeitig_SendenJedeErinnerungGenauEinmal()
    {
        _kit.Answer(200, TimeSpan.FromMilliseconds(100));
        await using var first = await _kit.StartAsync(postgres);
        await using var second = await _kit.RestartAsync(first);
        await _kit.ConnectAsync(first.Anna, "anna");
        await _kit.ConnectAsync(first.Bert, "bert", "Europe/London");
        var expected = new List<string>();
        for (var index = 0; index < 8; index++)
        {
            await ReminderTestKit.NewReminderAsync(first.Anna, $"Anna {index}", "2026-12-24T13:00");
            await ReminderTestKit.NewReminderAsync(first.Bert, $"Bert {index}", "2026-12-24T12:00");
            expected.AddRange([$"Anna {index}", $"Bert {index}"]);
        }

        for (var round = 0; round < 3; round++)
        {
            await Task.WhenAll(ReminderTestKit.RunAsync(first), ReminderTestKit.RunAsync(second), ReminderTestKit.RunAsync(first));
        }

        Assert.Equal(expected.Order(StringComparer.Ordinal), _kit.Sent().Select(sent => sent.Message).Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("de", "Eine Aufgabe ist fällig")]
    [InlineData("en", "A task is due")]
    [InlineData("nb", "En oppgave forfaller")]
    public async Task Service_TitelVerborgen_SendetHinweisInDerSpracheDesServers(string culture, string expected)
    {
        _kit.Answer(200);
        await using var server = await _kit.StartAsync(postgres);
        await _kit.ConnectAsync(server.Anna, "anna", hideTitle: true);
        await ReminderTestKit.NewReminderAsync(server.Anna, "Geheim", "2026-12-24T13:00");
        using var service = new ReminderDeliveryService(
            server.Services.GetRequiredService<IServiceScopeFactory>(), NullLogger<ReminderDeliveryService>.Instance);
        var previous = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo(culture);
            await service.RunOnceAsync(Ct);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }

        Assert.Equal([("anna", "Huskety", expected)], _kit.Sent());
    }
}
