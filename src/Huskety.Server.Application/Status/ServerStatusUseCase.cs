using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Application.Status;

internal sealed class ServerStatusUseCase(IServerStatusStore store, IMaintenanceRunLog maintenance) : IServerStatusUseCase
{
    public Task<bool> IsHealthyAsync(CancellationToken cancellationToken) => store.CanConnectAsync(cancellationToken);

    public async Task<ServerStatus> GetAsync(CancellationToken cancellationToken)
    {
        var statistics = await store.ReadStatisticsAsync(cancellationToken);
        return new ServerStatus(
            ServerInfo.ServerVersion,
            statistics.AccountCount,
            statistics.DatabaseSizeBytes,
            statistics.NtfyErrorAccountCount,
            maintenance.Last);
    }
}
