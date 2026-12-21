namespace Huskety.App.Application.Reminders;

/// <summary>Setzt und liest die Erinnerung einer Aufgabe (hoechstens eine). Gemeldet wird sie erst in einer spaeteren Etappe.</summary>
public interface IReminderService
{
    /// <summary>Groesster Abstand vor der Faelligkeit in Minuten (30 Tage).</summary>
    public const int MaxMinutesBefore = 43200;

    /// <summary>Die Erinnerung der Aufgabe oder null.</summary>
    Task<ReminderDto?> GetAsync(Guid taskId, CancellationToken cancellationToken);

    /// <summary>
    /// Setzt die Erinnerung oder entfernt sie (<paramref name="reminder"/> ist null). Eine Erinnerung vor der Faelligkeit
    /// braucht eine Aufgabe mit Faelligkeitstag; eine feste Erinnerung braucht Tag und Uhrzeit. Sonst <see cref="ArgumentException"/>.
    /// </summary>
    Task SetAsync(Guid taskId, ReminderDto? reminder, CancellationToken cancellationToken);
}
