using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Huskety.Contracts;
using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Sync;
using Huskety.Server.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static Huskety.Server.Tests.Api.SyncClientExtensions;

namespace Huskety.Server.Tests.Api;

[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class SyncPullApiTests(PostgresFixture postgres)
{
    private static readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    private static async Task RunMaintenanceAsync(ApiTestServer server)
    {
        await using var scope = server.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ISyncMaintenanceUseCase>().RunAsync(_ct);
    }

    /// <summary>Ein Zugriffstoken laeuft nicht ab wie die Sitzung (90 Tage), taugt also fuer ein Geraet, das lange offline war.</summary>
    private static async Task<HttpClient> WithTokenAsync(ApiTestServer server, string access = AccessLevels.ReadWrite)
    {
        var created = await server.Anna.PostAsJsonAsync(ApiRoutes.AccessTokens, new CreateAccessTokenRequest("Geraet", access, null), _ct)
            .ReadAsync<CreatedAccessTokenResponse>();
        var client = server.Anonymous();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", created.Token);
        return client;
    }

    [Fact]
    public async Task Pull_ZweiGeraete_BekommenDenselbenStand()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var id = Guid.CreateVersion7();
        await server.Anna.PushAsync("geraet-a", TaskChange(id, "title", "Brot"), TaskChange(id, "completed", true));

        var pull = await server.Anna.PullAsync();

        Assert.Equal("Brot", pull.Field(id, "title").Text());
        Assert.True(pull.Field(id, "completed").Value.GetBoolean());
        Assert.False(pull.HasMore);
        Assert.False(pull.Reset);
    }

    [Fact]
    public async Task Pull_ChangesViaRest_ErscheinenMitFortlaufenderNummer()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var folder = await server.Anna.NewFolderAsync("Privat");
        var first = await server.Anna.PullAsync();

        var task = await server.Anna.NewTaskAsync("Neu");
        var second = await server.Anna.PullAsync(first.NextCursor);

        Assert.Equal("Privat", first.Field(folder.Id, "name").Text());
        Assert.All(second.Changes, change => Assert.Equal(task.Id, change.Id));
        Assert.True(second.NextCursor > first.NextCursor);
    }

    [Fact]
    public async Task Pull_ImSeitenabruf_LiefertAlleOhneLuecken()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var ids = new List<Guid>();
        for (var index = 0; index < 5; index++)
        {
            ids.Add((await server.Anna.NewTaskAsync($"Aufgabe {index}")).Id);
        }

        var seen = new List<Guid>();
        var cursor = 0L;
        PullResponse page;
        do
        {
            page = await server.Anna.PullAsync(cursor, limit: 2);
            seen.AddRange(page.Changes.Select(change => change.Id).Distinct());
            cursor = page.NextCursor;
        }
        while (page.HasMore);

        Assert.Equal(ids.Order(), seen.Order());
        Assert.Equal(cursor, (await server.Anna.PullAsync(cursor)).NextCursor);
    }

    [Fact]
    public async Task Pull_GeraetNachMehrAls90TagenOffline_BekommtResetUndHoltAbNullNeu()
    {
        var clock = new AdvancingTimeProvider();
        await using var server = await ApiTestServer.StartAsync(postgres, clock);
        var gone = await server.Anna.NewTaskAsync("Wird geloescht");
        var kept = await server.Anna.NewTaskAsync("Bleibt");
        var staleCursor = (await server.Anna.PullAsync()).NextCursor;
        await server.Anna.DeleteApiAsync(ApiClientExtensions.TaskUrl(gone.Id));
        using var device = await WithTokenAsync(server);

        clock.Advance(TimeSpan.FromDays(31));
        await RunMaintenanceAsync(server);
        var withTombstone = await device.PullAsync(staleCursor);
        clock.Advance(TimeSpan.FromDays(91));
        await RunMaintenanceAsync(server);
        var stale = await device.PullAsync(staleCursor);
        var full = await device.PullAsync();

        Assert.Contains(withTombstone.Changes, change => change.Id == gone.Id && change.Field == SyncKinds.PurgedField);
        Assert.True(stale.Reset);
        Assert.Empty(stale.Changes);
        Assert.False(full.Reset);
        Assert.DoesNotContain(full.Changes, change => change.Id == gone.Id);
        Assert.Contains(full.Changes, change => change.Id == kept.Id);
        Assert.False((await device.PullAsync(full.NextCursor)).Reset);
    }

    [Fact]
    public async Task Maintenance_KontoIstGesperrt_WartetMitDemLoeschenBisZumEndeDerSperre()
    {
        var clock = new AdvancingTimeProvider();
        await using var server = await ApiTestServer.StartAsync(postgres, clock);
        var task = await server.Anna.NewTaskAsync("Im Papierkorb");
        await server.Anna.DeleteApiAsync(ApiClientExtensions.TaskUrl(task.Id));
        await using var holder = server.Services.CreateAsyncScope();
        var ownerId = (await holder.ServiceProvider.GetRequiredService<HusketyDbContext>().Tasks.SingleAsync(_ct)).OwnerId;
        clock.Advance(TimeSpan.FromDays(31));

        var transaction = await holder.ServiceProvider.GetRequiredService<ISyncStore>().BeginAsync(ownerId, _ct);
        var maintenance = RunMaintenanceAsync(server);
        await Task.Delay(TimeSpan.FromMilliseconds(500), _ct);
        var blocked = !maintenance.IsCompleted;
        await transaction.DisposeAsync();
        await maintenance;

        Assert.True(blocked);
        Assert.Contains((await server.Anna.PullAsync()).Changes, change => change.Id == task.Id && change.Field == SyncKinds.PurgedField);
    }

    [Fact]
    public async Task Pull_PapierkorbEintragVorAblaufDerFrist_BleibtErhalten()
    {
        var clock = new AdvancingTimeProvider();
        await using var server = await ApiTestServer.StartAsync(postgres, clock);
        var task = await server.Anna.NewTaskAsync("Im Papierkorb");
        await server.Anna.DeleteApiAsync(ApiClientExtensions.TaskUrl(task.Id));

        clock.Advance(TimeSpan.FromDays(29));
        await RunMaintenanceAsync(server);

        var pull = await server.Anna.PullAsync();
        Assert.True(pull.Field(task.Id, "deleted").Value.GetBoolean());
    }

    [Theory]
    [InlineData("cursor=-1")]
    [InlineData("limit=0")]
    [InlineData("limit=501")]
    public async Task Pull_UngueltigeParameter_LiefertValidierungsfehler(string query)
    {
        await using var server = await ApiTestServer.StartAsync(postgres);

        var response = await server.Anna.GetApiAsync($"{ApiRoutes.SyncPull}?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Pull_FremderNutzer_SiehtNichtsVonAnna()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        await server.Anna.NewTaskAsync("Geheim");
        await server.Anna.NewFolderAsync("Privat");

        var pull = await server.Bert.PullAsync();

        Assert.Empty(pull.Changes);
        Assert.Equal(0, pull.NextCursor);
    }

    [Fact]
    public async Task Sync_MitLeseToken_DarfAbholenAberNichtSenden()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        using var client = await WithTokenAsync(server, AccessLevels.Read);

        var push = await client.PushRawAsync("geraet-a", TaskChange(Guid.CreateVersion7(), "title", "x"));
        var pull = await client.GetApiAsync(ApiRoutes.SyncPull);

        Assert.Equal(HttpStatusCode.Forbidden, push.StatusCode);
        Assert.Equal(HttpStatusCode.OK, pull.StatusCode);
    }

    [Theory]
    [InlineData("POST", ApiRoutes.SyncPush)]
    [InlineData("GET", ApiRoutes.SyncPull)]
    public async Task Endpunkt_OhneAnmeldung_LiefertUnauthorized(string method, string url)
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        using var anonymous = server.Anonymous();

        var response = await anonymous.SendAsync(new HttpRequestMessage(new HttpMethod(method), url), _ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
