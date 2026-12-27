using Huskety.Server.Application.Sync;

namespace Huskety.Server.Api.Composition;

/// <summary>Raeumt den Abgleich taeglich auf (Papierkorb nach 30 Tagen, Loeschmarkierungen nach 90 Tagen, alte Aenderungs-IDs).</summary>
internal sealed partial class SyncMaintenanceService(IServiceScopeFactory scopes, ILogger<SyncMaintenanceService> logger)
    : BackgroundService
{
    private static readonly TimeSpan _startDelay = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan _interval = TimeSpan.FromDays(1);

    /// <summary>Uhr fuer Wartezeiten. Bewusst nicht die Uhr der Use Cases aus der Dienstesammlung, nur Tests tauschen sie aus.</summary>
    internal TimeProvider Clock { get; init; } = TimeProvider.System;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            // Bewusst die Systemuhr: Das Aufraeumen zaehlt in echten Tagen, unabhaengig von der Uhr der Use Cases.
            await Task.Delay(_startDelay, Clock, stoppingToken);
            using var timer = new PeriodicTimer(_interval, Clock);
            do
            {
                await RunOnceAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // Der Server faehrt herunter.
        }
    }

    private async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<ISyncMaintenanceUseCase>().RunAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Ohne Inhalte: nur die Fehlerart. Der naechste Lauf versucht es erneut.
            LogFailure(exception.GetType().Name);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Sync maintenance failed: {Error}")]
    private partial void LogFailure(string error);
}
