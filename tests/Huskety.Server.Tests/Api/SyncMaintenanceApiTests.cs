using System.Net.Http.Headers;
using System.Net.Http.Json;
using Huskety.Contracts;
using Huskety.Server.Api.Composition;
using Huskety.Server.Application.Sync;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using static Huskety.Server.Tests.Api.SyncClientExtensions;

namespace Huskety.Server.Tests.Api;

[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class SyncMaintenanceApiTests(PostgresFixture postgres)
{
    private static readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    private static async Task RunMaintenanceAsync(ApiTestServer server)
    {
        await using var scope = server.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ISyncMaintenanceUseCase>().RunAsync(_ct);
    }

    private static async Task<HttpClient> WithTokenAsync(ApiTestServer server, HttpClient? owner = null)
    {
        var created = await (owner ?? server.Anna)
            .PostAsJsonAsync(ApiRoutes.AccessTokens, new CreateAccessTokenRequest("Geraet", AccessLevels.ReadWrite, null), _ct)
            .ReadAsync<CreatedAccessTokenResponse>();
        var client = server.Anonymous();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", created.Token);
        return client;
    }

    [Fact]
    public async Task Push_ChangeIdVorAblaufDerFrist_WirdAlsBekanntIgnoriertUndBestaetigt()
    {
        var clock = new AdvancingTimeProvider();
        await using var server = await ApiTestServer.StartAsync(postgres, clock);
        var id = Guid.CreateVersion7();
        var changeId = Guid.NewGuid();
        await server.Anna.PushAsync("geraet-a", TaskChange(id, "title", "Erst", T0, changeId));

        clock.Advance(TimeSpan.FromDays(89));
        await RunMaintenanceAsync(server);
        var again = await server.Anna.PushAsync("geraet-a", TaskChange(id, "title", "Zweit", T0.AddDays(1), changeId));

        Assert.Equal(SyncKinds.Accepted, again.Results.Single().Status);
        Assert.Equal("Erst", (await server.Anna.PullAsync()).Field(id, "title").Text());
    }

    [Fact]
    public async Task Push_ChangeIdNachAblaufDerFrist90Tage_WirdVergessenUndNeuAngewendet()
    {
        var clock = new AdvancingTimeProvider();
        await using var server = await ApiTestServer.StartAsync(postgres, clock);
        using var device = await WithTokenAsync(server);
        var id = Guid.CreateVersion7();
        var changeId = Guid.NewGuid();
        await device.PushAsync("geraet-a", TaskChange(id, "title", "Erst", T0, changeId));

        clock.Advance(TimeSpan.FromDays(91));
        await RunMaintenanceAsync(server);
        var again = await device.PushAsync("geraet-a", TaskChange(id, "title", "Zweit", T0.AddDays(1), changeId));

        Assert.Equal(SyncKinds.Accepted, again.Results.Single().Status);
        Assert.Equal("Zweit", (await device.PullAsync()).Field(id, "title").Text());
    }

    [Fact]
    public async Task Pruning_ZweiKontenMitAbgelaufenenLoeschmarkierungen_BeideBekommenResetUndDanachRuhe()
    {
        var clock = new AdvancingTimeProvider();
        await using var server = await ApiTestServer.StartAsync(postgres, clock);
        var accounts = new List<HttpClient>();
        var kept = new List<TaskResponse>();
        var cursors = new List<long>();
        foreach (var user in new[] { server.Anna, server.Bert })
        {
            var account = await WithTokenAsync(server, user);
            accounts.Add(account);
            kept.Add(await account.NewTaskAsync("Bleibt"));
            cursors.Add((await account.PullAsync()).NextCursor);
            var gone = await account.NewTaskAsync("Wird geloescht");
            await account.DeleteApiAsync(ApiClientExtensions.TaskUrl(gone.Id));
        }

        clock.Advance(TimeSpan.FromDays(31));
        await RunMaintenanceAsync(server);
        clock.Advance(TimeSpan.FromDays(91));
        await RunMaintenanceAsync(server);

        for (var index = 0; index < accounts.Count; index++)
        {
            var stale = await accounts[index].PullAsync(cursors[index]);
            var fresh = await accounts[index].PullAsync();
            var settled = await accounts[index].PullAsync(fresh.NextCursor);
            Assert.True(stale.Reset);
            Assert.False(fresh.Reset);
            Assert.Equal(new[] { kept[index].Id }, fresh.Changes.Select(change => change.Id).Distinct());
            Assert.False(settled.Reset);
            Assert.Empty(settled.Changes);
        }
    }

    [Fact]
    public async Task Service_ZweiLaeufe_RuftDieWartungJeLaufAufUndUeberlebtFehler()
    {
        var runs = 0;
        var secondRun = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var maintenance = new CountingMaintenance(() =>
        {
            if (++runs == 2)
            {
                secondRun.SetResult();
            }

            return runs == 1 ? throw new InvalidOperationException("Datenbank nicht erreichbar") : Task.CompletedTask;
        });
        await using var services = new ServiceCollection().AddSingleton<ISyncMaintenanceUseCase>(maintenance).BuildServiceProvider();
        using var service = new SyncMaintenanceService(
            services.GetRequiredService<IServiceScopeFactory>(), NullLogger<SyncMaintenanceService>.Instance)
        {
            Clock = new SkippingTimeProvider(),
        };

        await service.StartAsync(_ct);
        await secondRun.Task.WaitAsync(TimeSpan.FromSeconds(30), _ct);
        await service.StopAsync(_ct);

        Assert.Equal(2, runs);
    }

    private sealed class CountingMaintenance(Func<Task> run) : ISyncMaintenanceUseCase
    {
        public Task RunAsync(CancellationToken cancellationToken) => run();
    }

    [Fact]
    public async Task Pull_CursorAufDemStichtagNachDemAufraeumen_BekommtKeinResetSondernDieEintraegeErneut()
    {
        var clock = new AdvancingTimeProvider();
        await using var server = await ApiTestServer.StartAsync(postgres, clock);
        var gone = await server.Anna.NewTaskAsync("Wird geloescht");
        var first = await server.Anna.NewTaskAsync("Eins");
        var second = await server.Anna.NewTaskAsync("Zwei");
        await server.Anna.DeleteApiAsync(ApiClientExtensions.TaskUrl(gone.Id));
        using var device = await WithTokenAsync(server);

        clock.Advance(TimeSpan.FromDays(31));
        await RunMaintenanceAsync(server);
        var cursor = (await device.PullAsync()).NextCursor;
        clock.Advance(TimeSpan.FromDays(91));
        await RunMaintenanceAsync(server);
        var after = await device.PullAsync(cursor);
        var settled = await device.PullAsync(after.NextCursor);

        Assert.False(after.Reset);
        Assert.Equal(new[] { first.Id, second.Id }.Order(), after.Changes.Select(change => change.Id).Distinct().Order());
        Assert.All(after.Changes, change => Assert.NotEqual(gone.Id, change.Id));
        Assert.True(after.NextCursor > cursor);
        Assert.Empty(settled.Changes);
        Assert.False(settled.Reset);
    }
}
