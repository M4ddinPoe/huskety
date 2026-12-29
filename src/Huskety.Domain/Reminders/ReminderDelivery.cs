namespace Huskety.Domain.Reminders;

/// <summary>
/// Zustellung einer Erinnerung per ntfy. Der Schluessel aus Aufgabe und <see cref="ReminderAt"/> ist eindeutig, so wird
/// jede Erinnerung genau einmal zugestellt, auch bei mehreren Server-Instanzen und nach einem Neustart.
/// Nur auf dem Server, wird nicht abgeglichen. Angelegt und weitergeschrieben wird sie nur in einzelnen SQL-Befehlen
/// (siehe <c>ReminderDeliveryStore</c>), damit mehrere Instanzen sich nicht in die Quere kommen.
/// </summary>
public sealed class ReminderDelivery
{
    private ReminderDelivery()
    {
    }

    public Guid TaskId { get; private set; }

    /// <summary>Lokale Wanduhrzeit der Erinnerung ohne Zeitzone, wie in der Aufgabe.</summary>
    public DateTime ReminderAt { get; private set; }

    public ReminderDeliveryStatus Status { get; private set; }

    /// <summary>Zahl der begonnenen Versuche.</summary>
    public int Attempts { get; private set; }

    /// <summary>Ab wann eine Instanz den naechsten Versuch uebernehmen darf. Waehrend eines Versuchs gilt er als Sperre.</summary>
    public DateTimeOffset NextAttemptAt { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Zeitpunkt der Zustellung oder des letzten, endgueltig fehlgeschlagenen Versuchs.</summary>
    public DateTimeOffset? FinishedAt { get; private set; }
}
