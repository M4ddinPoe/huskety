using Huskety.Server.Api.Resources;
using Huskety.Server.Application.Reminders;
using Microsoft.Extensions.Localization;

namespace Huskety.Server.Api.Composition;

/// <summary>
/// Stellt Erinnerungen per ntfy zu: gleich beim Start und dann alle 30 Sekunden. Laeuft auf jeder Instanz, die
/// Zustellungen sorgen dafuer, dass jede Erinnerung trotzdem genau einmal ankommt.
/// </summary>
internal sealed partial class ReminderDeliveryService(IServiceScopeFactory scopes, ILogger<ReminderDeliveryService> logger)
    : BackgroundService
{
    /// <summary>Uhr fuer Wartezeiten. Bewusst nicht die Uhr der Use Cases aus der Dienstesammlung, nur Tests tauschen sie aus.</summary>
    internal TimeProvider Clock { get; init; } = TimeProvider.System;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            // Nicht im Start des Hosts laufen: Der erste Durchgang beginnt erst, wenn der Server schon antwortet.
            await Task.Yield();
            await RunOnceAsync(stoppingToken);
            using var timer = new PeriodicTimer(ReminderSchedule.Interval, Clock);
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await RunOnceAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            // Der Server faehrt herunter.
        }
    }

    /// <summary>
    /// Ein Durchgang. Der Text fuer verborgene Titel kommt in der Sprache des Servers (Kultur des Prozesses), weil das Konto
    /// keine eigene Sprache hat.
    /// </summary>
    internal async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var text = scope.ServiceProvider.GetRequiredService<IStringLocalizer<NtfyStrings>>();
            await scope.ServiceProvider.GetRequiredService<IReminderDeliveryUseCase>().RunAsync(text["ReminderHiddenTitle"], cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Ohne Inhalte: nur die Fehlerart. Der naechste Durchgang versucht es erneut.
            LogFailure(exception.GetType().Name);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Reminder delivery failed: {Error}")]
    private partial void LogFailure(string error);
}
