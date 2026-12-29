namespace Huskety.Domain.Reminders;

/// <summary>Stand der ntfy-Zustellung einer Erinnerung.</summary>
public enum ReminderDeliveryStatus
{
    /// <summary>Noch nicht zugestellt, der naechste Versuch steht bei <see cref="ReminderDelivery.NextAttemptAt"/> an.</summary>
    Pending,

    Sent,

    /// <summary>Alle Versuche sind fehlgeschlagen, der Fehler steht in der ntfy-Anbindung des Kontos.</summary>
    Failed,
}
