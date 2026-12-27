using Huskety.App.Application;
using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Sync;
using Huskety.App.Infrastructure;
using Huskety.App.Tests.Persistence;
using Huskety.App.ViewModels.Sync;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.App.Tests.Sync;

public sealed class SyncCompositionTests : IDisposable
{
    private readonly TestDatabase _database = new();

    public void Dispose() => _database.Dispose();

    private ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IDatabasePathProvider>(_database);
        services.AddAppInfrastructure();
        services.AddAppApplication();
        services.AddSingleton<SyncIndicatorViewModel>();
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task BuildServiceProvider_Abgleich_LaesstSichAufloesen()
    {
        await using var provider = BuildProvider();

        Assert.NotNull(provider.GetRequiredService<ISyncService>());
        Assert.NotNull(provider.GetRequiredService<ISyncScheduler>());
        Assert.NotNull(provider.GetRequiredService<SyncIndicatorViewModel>());
    }

    [Fact]
    public async Task DeviceId_ZweiMalGelesen_BleibtGleichUndIstKeinPlatzhalter()
    {
        await using var first = BuildProvider();
        var id = first.GetRequiredService<IDeviceIdProvider>().DeviceId;
        await using var second = BuildProvider();

        Assert.NotEqual(Guid.Empty, id);
        Assert.Equal(id, second.GetRequiredService<IDeviceIdProvider>().DeviceId);
    }
}
