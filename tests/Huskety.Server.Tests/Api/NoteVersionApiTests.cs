using System.Net;
using Huskety.Contracts;
using Huskety.Server.Application.Sync;
using Microsoft.Extensions.DependencyInjection;
using static Huskety.Server.Tests.Api.SyncClientExtensions;

namespace Huskety.Server.Tests.Api;

/// <summary>Aufgehobene Notizfassungen: Aufheben beim Zusammenfuehren, Wiederherstellen, Ablauf und fremde Konten.</summary>
[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class NoteVersionApiTests(PostgresFixture postgres)
{
    private static readonly CancellationToken _ct = TestContext.Current.CancellationToken;
    private static readonly FixedTimeProvider _clock = new();

    private static string VersionsUrl(Guid taskId) => ApiClientExtensions.TaskUrl(taskId) + "/note-versions";

    private static Task<List<NoteVersionResponse>> VersionsAsync(HttpClient client, Guid taskId) =>
        client.GetApiAsync(VersionsUrl(taskId)).ReadAsync<List<NoteVersionResponse>>();

    private static long Count(PullResponse pull, Guid taskId) =>
        pull.Changes.SingleOrDefault(change => change.Id == taskId && change.Field == "noteVersionCount")?.Value.GetInt64() ?? 0;

    [Fact]
    public async Task Push_AeltereNotizEinesAnderenGeraets_WirdAufgehobenUndGezaehlt()
    {
        await using var server = await ApiTestServer.StartAsync(postgres, _clock);
        var id = Guid.CreateVersion7();
        await server.Anna.PushAsync("geraet-a", TaskChange(id, "note", "Neu", T0.AddMinutes(-1)));

        await server.Anna.PushAsync("geraet-b", TaskChange(id, "note", "Alt", T0.AddMinutes(-2)));

        var pull = await server.Anna.PullAsync();
        Assert.Equal("Neu", pull.Field(id, "note").Text());
        Assert.Equal(1, Count(pull, id));
        var version = Assert.Single(await VersionsAsync(server.Anna, id));
        Assert.Equal("Alt", version.Text);
        Assert.Equal("geraet-b", version.DeviceId);
        Assert.Equal(T0.AddMinutes(-2), version.ChangedAt);
        Assert.Equal(T0.AddDays(30), version.ExpiresAt);
    }

    [Fact]
    public async Task Push_NeuereNotizEinesAnderenGeraets_HebtDieUeberschriebeneFassungAuf()
    {
        await using var server = await ApiTestServer.StartAsync(postgres, _clock);
        var id = Guid.CreateVersion7();
        await server.Anna.PushAsync("geraet-a", TaskChange(id, "note", "Erst", T0.AddMinutes(-2)));

        await server.Anna.PushAsync("geraet-b", TaskChange(id, "note", "Zweit", T0.AddMinutes(-1)));

        Assert.Equal("Zweit", (await server.Anna.PullAsync()).Field(id, "note").Text());
        Assert.Equal("Erst", Assert.Single(await VersionsAsync(server.Anna, id)).Text);
    }

    [Fact]
    public async Task Push_GleicherZeitstempel_GewinntDieGroessereGeraeteIdUndDieAndereBleibtErhalten()
    {
        await using var server = await ApiTestServer.StartAsync(postgres, _clock);
        var id = Guid.CreateVersion7();
        await server.Anna.PushAsync("geraet-b", TaskChange(id, "note", "Von B", T0));

        await server.Anna.PushAsync("geraet-a", TaskChange(id, "note", "Von A", T0));

        Assert.Equal("Von B", (await server.Anna.PullAsync()).Field(id, "note").Text());
        Assert.Equal("Von A", Assert.Single(await VersionsAsync(server.Anna, id)).Text);
    }

    [Fact]
    public async Task Push_DasselbeGeraetUeberschreibtSeineNotiz_HebtNichtsAuf()
    {
        await using var server = await ApiTestServer.StartAsync(postgres, _clock);
        var id = Guid.CreateVersion7();
        await server.Anna.PushAsync("geraet-a", TaskChange(id, "note", "Erst", T0.AddMinutes(-2)));

        await server.Anna.PushAsync("geraet-a", TaskChange(id, "note", "Zweit", T0.AddMinutes(-1)));

        Assert.Empty(await VersionsAsync(server.Anna, id));
        Assert.Equal(0, Count(await server.Anna.PullAsync(), id));
    }

    [Fact]
    public async Task Patch_UeberschreibtEineNotizVonEinemAnderenGeraet_HebtDieBisherigeAuf()
    {
        await using var server = await ApiTestServer.StartAsync(postgres, _clock);
        var id = Guid.CreateVersion7();
        await server.Anna.PushAsync("geraet-a", TaskChange(id, "title", "Aufgabe", T0.AddMinutes(-3)), TaskChange(id, "note", "Vom Geraet", T0.AddMinutes(-2)));

        var response = await server.Anna.PatchJsonAsync(ApiClientExtensions.TaskUrl(id), """{"note":"Per REST"}""");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Vom Geraet", Assert.Single(await VersionsAsync(server.Anna, id)).Text);
    }

    [Fact]
    public async Task Push_MehrAlsZehnFassungen_BehaeltDieNeuestenZehn()
    {
        await using var server = await ApiTestServer.StartAsync(postgres, _clock);
        var id = Guid.CreateVersion7();
        await server.Anna.PushAsync("geraet-z", TaskChange(id, "note", "Aktuell", T0));
        for (var index = 1; index <= 12; index++)
        {
            await server.Anna.PushAsync("geraet-a", TaskChange(id, "note", $"Alt {index}", T0.AddSeconds(-index)));
        }

        var versions = await VersionsAsync(server.Anna, id);

        Assert.Equal(10, versions.Count);
        Assert.Equal(10, Count(await server.Anna.PullAsync(), id));
    }

    [Fact]
    public async Task Restore_Fassung_WirdZurNotizUndDieBisherigeBleibtAlsFassung()
    {
        await using var server = await ApiTestServer.StartAsync(postgres, _clock);
        var id = Guid.CreateVersion7();
        await server.Anna.PushAsync("geraet-a", TaskChange(id, "note", "Neu", T0.AddMinutes(-1)));
        await server.Anna.PushAsync("geraet-b", TaskChange(id, "note", "Alt", T0.AddMinutes(-2)));
        var lost = Assert.Single(await VersionsAsync(server.Anna, id));

        var response = await server.Anna.PostEmptyAsync(VersionsUrl(id) + $"/{lost.Id}/restore");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Alt", (await response.ReadAsync<TaskResponse>()).Note);
        var pull = await server.Anna.PullAsync();
        Assert.Equal("Alt", pull.Field(id, "note").Text());
        Assert.Equal(1, Count(pull, id));
        Assert.Equal("Neu", Assert.Single(await VersionsAsync(server.Anna, id)).Text);
    }

    [Fact]
    public async Task Restore_UnbekannteFassung_LiefertNotFound()
    {
        await using var server = await ApiTestServer.StartAsync(postgres, _clock);
        var task = await server.Anna.NewTaskAsync("Aufgabe");

        var response = await server.Anna.PostEmptyAsync(VersionsUrl(task.Id) + $"/{Guid.NewGuid()}/restore");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Versions_FremderNutzer_KannWederLesenNochWiederherstellen()
    {
        await using var server = await ApiTestServer.StartAsync(postgres, _clock);
        var id = Guid.CreateVersion7();
        await server.Anna.PushAsync("geraet-a", TaskChange(id, "note", "Neu", T0.AddMinutes(-1)));
        await server.Anna.PushAsync("geraet-b", TaskChange(id, "note", "Alt", T0.AddMinutes(-2)));
        var lost = Assert.Single(await VersionsAsync(server.Anna, id));

        Assert.Equal(HttpStatusCode.NotFound, (await server.Bert.GetApiAsync(VersionsUrl(id))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await server.Bert.PostEmptyAsync(VersionsUrl(id) + $"/{lost.Id}/restore")).StatusCode);
        Assert.Equal("Neu", (await server.Anna.PullAsync()).Field(id, "note").Text());
    }

    [Fact]
    public async Task Versions_AufgabeImPapierkorb_GiltAlsNichtVorhanden()
    {
        await using var server = await ApiTestServer.StartAsync(postgres, _clock);
        var id = Guid.CreateVersion7();
        await server.Anna.PushAsync("geraet-a", TaskChange(id, "note", "Neu", T0.AddMinutes(-1)));
        await server.Anna.PushAsync("geraet-b", TaskChange(id, "note", "Alt", T0.AddMinutes(-2)));
        await server.Anna.DeleteApiAsync(ApiClientExtensions.TaskUrl(id));

        Assert.Equal(HttpStatusCode.NotFound, (await server.Anna.GetApiAsync(VersionsUrl(id))).StatusCode);
    }

    [Fact]
    public async Task Wartung_FassungNach30Tagen_VerschwindetUndDieZahlSinkt()
    {
        var clock = new AdvancingTimeProvider();
        await using var server = await ApiTestServer.StartAsync(postgres, clock);
        var id = Guid.CreateVersion7();
        var now = clock.GetUtcNow();
        await server.Anna.PushAsync("geraet-a", TaskChange(id, "note", "Neu", now.AddMinutes(-1)));
        await server.Anna.PushAsync("geraet-b", TaskChange(id, "note", "Alt", now.AddMinutes(-2)));
        clock.Advance(TimeSpan.FromDays(29));
        await server.Anna.PushAsync("geraet-b", TaskChange(id, "note", "Noch aelter", now.AddMinutes(-3)));
        Assert.Equal(2, (await VersionsAsync(server.Anna, id)).Count);

        clock.Advance(TimeSpan.FromDays(2));
        await RunMaintenanceAsync(server);

        Assert.Equal("Noch aelter", Assert.Single(await VersionsAsync(server.Anna, id)).Text);
        Assert.Equal(1, Count(await server.Anna.PullAsync(), id));
    }

    [Fact]
    public async Task Wartung_AufgabeWirdEndgueltigEntfernt_NimmtIhreFassungenMit()
    {
        var clock = new AdvancingTimeProvider();
        await using var server = await ApiTestServer.StartAsync(postgres, clock);
        var id = Guid.CreateVersion7();
        var now = clock.GetUtcNow();
        await server.Anna.PushAsync("geraet-a", TaskChange(id, "note", "Neu", now.AddMinutes(-1)));
        await server.Anna.PushAsync("geraet-b", TaskChange(id, "note", "Alt", now.AddMinutes(-2)));
        await server.Anna.DeleteApiAsync(ApiClientExtensions.TaskUrl(id));

        clock.Advance(TimeSpan.FromDays(31));
        await RunMaintenanceAsync(server);

        Assert.Equal(HttpStatusCode.NotFound, (await server.Anna.GetApiAsync(VersionsUrl(id))).StatusCode);
        await using var scope = server.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<Huskety.Server.Infrastructure.Persistence.HusketyDbContext>();
        Assert.Empty(db.NoteVersions.Where(version => version.TaskId == id));
    }

    private static async Task RunMaintenanceAsync(ApiTestServer server)
    {
        await using var scope = server.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ISyncMaintenanceUseCase>().RunAsync(_ct);
    }
}
