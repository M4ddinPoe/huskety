namespace Huskety.App.Application.Reminders;

/// <summary>
/// Setzt und liest die Erinnerung einer Aufgabe (hoechstens eine). Gemeldet wird sie ueber <see cref="IReminderAlarms"/>;
/// beim Setzen fragt der Kopf, falls noetig, nach der Erlaubnis fuer Meldungen.
/// </summary>
public interface IReminderService
{
    /// <summary>Groesster Abstand vor der Faelligkeit in Minuten (30 Tage).</summary>
    public const int MaxMinutesBefore = 43200;

    /// <summary>Die Erinnerung der Aufgabe als fester Zeitpunkt (Tag und Uhrzeit) oder null.</summary>
    Task<ReminderDto?> GetAsync(Guid taskId, CancellationToken cancellationToken);

    /// <summary>
    /// Setzt die Erinnerung oder entfernt sie (<paramref name="reminder"/> ist null). Gespeichert wird immer ein fester Zeitpunkt:
    /// eine Erinnerung vor der Faelligkeit (Schnellwahl) wird beim Setzen umgerechnet und folgt einer spaeteren Aenderung der
    /// Faelligkeit nicht. Sie braucht eine Aufgabe mit Faelligkeitstag (ohne Uhrzeit gilt 09:00); eine feste Erinnerung braucht
    /// Tag und Uhrzeit. Sonst <see cref="ArgumentException"/>.
    /// </summary>
    Task SetAsync(Guid taskId, ReminderDto? reminder, CancellationToken cancellationToken);
}
