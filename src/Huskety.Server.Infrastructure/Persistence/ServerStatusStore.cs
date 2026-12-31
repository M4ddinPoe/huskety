using Huskety.Server.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Huskety.Server.Infrastructure.Persistence;

internal sealed class ServerStatusStore(HusketyDbContext db) : IServerStatusStore
{
    // Kuerzer als das Zeitlimit des Docker-Healthchecks, damit /health rechtzeitig mit 503 antwortet.
    private static readonly TimeSpan _connectTimeout = TimeSpan.FromSeconds(5);

    public async Task<bool> CanConnectAsync(CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_connectTimeout);
        try
        {
            // CanConnectAsync faengt Verbindungsfehler selbst ab und liefert dann false.
            return await db.Database.CanConnectAsync(timeout.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return false;
        }
    }

    public async Task<ServerStatistics> ReadStatisticsAsync(CancellationToken cancellationToken)
    {
        var accounts = await db.Users.CountAsync(cancellationToken);
        var size = await db.Database
            .SqlQuery<long>($"SELECT pg_database_size(current_database()) AS \"Value\"")
            .SingleAsync(cancellationToken);
        var ntfyErrors = await db.NtfySettings.CountAsync(settings => settings.LastError != null, cancellationToken);
        return new ServerStatistics(accounts, size, ntfyErrors);
    }
}
