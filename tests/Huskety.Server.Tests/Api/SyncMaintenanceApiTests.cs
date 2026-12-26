using System.Net.Http.Headers;
using System.Net.Http.Json;
using Huskety.Contracts;
using Huskety.Server.Application.Sync;
using Microsoft.Extensions.DependencyInjection;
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

    private static async Task<HttpClient> WithTokenAsync(ApiTestServer server)
    {
        var created = await server.Anna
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

        clock.Advance(TimeSpan.FromDays(29));
        await RunMaintenanceAsync(server);
        var again = await server.Anna.PushAsync("geraet-a", TaskChange(id, "title", "Zweit", T0.AddDays(1), changeId));

        Assert.Equal(SyncKinds.Accepted, again.Results.Single().Status);
        Assert.Equal("Erst", (await server.Anna.PullAsync()).Field(id, "title").Text());
    }

    [Fact]
    public async Task Push_ChangeIdNachAblaufDerFrist30Tage_WirdVergessenUndNeuAngewendet()
    {
        var clock = new AdvancingTimeProvider();
        await using var server = await ApiTestServer.StartAsync(postgres, clock);
        var id = Guid.CreateVersion7();
        var changeId = Guid.NewGuid();
        await server.Anna.PushAsync("geraet-a", TaskChange(id, "title", "Erst", T0, changeId));

        clock.Advance(TimeSpan.FromDays(31));
        await RunMaintenanceAsync(server);
        var again = await server.Anna.PushAsync("geraet-a", TaskChange(id, "title", "Zweit", T0.AddDays(1), changeId));

        Assert.Equal(SyncKinds.Accepted, again.Results.Single().Status);
        Assert.Equal("Zweit", (await server.Anna.PullAsync()).Field(id, "title").Text());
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
