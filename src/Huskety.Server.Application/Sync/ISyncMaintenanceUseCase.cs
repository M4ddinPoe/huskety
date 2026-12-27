namespace Huskety.Server.Application.Sync;

/// <summary>Taegliches Aufraeumen des Abgleichs.</summary>
public interface ISyncMaintenanceUseCase
{
    /// <summary>
    /// Entfernt Eintraege, die seit 30 Tagen im Papierkorb liegen (mit Loeschmarkierung), Loeschmarkierungen nach 90 Tagen
    /// und bekannte Aenderungs-IDs nach 30 Tagen.
    /// </summary>
    Task RunAsync(CancellationToken cancellationToken);
}
