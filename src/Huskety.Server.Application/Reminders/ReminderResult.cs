namespace Huskety.Server.Application.Reminders;

/// <summary>Was nach einem Versuch mit der Zustellung geschieht.</summary>
public enum ReminderResult
{
    /// <summary>Zugestellt, ein frueherer Fehler der Anbindung gilt nicht mehr.</summary>
    Sent,

    /// <summary>Fehlgeschlagen, der naechste Versuch ist schon beim Uebernehmen angesetzt worden.</summary>
    Retry,

    /// <summary>Auch der letzte Versuch ist fehlgeschlagen, der Fehler kommt in die Anbindung.</summary>
    Failed,

    /// <summary>
    /// Nichts gesendet, weil die Erinnerung (noch) nicht gilt: erledigt, geaendert, ohne Anbindung, noch nicht faellig oder zu
    /// alt. Die Zustellung wird entfernt; gilt die Erinnerung spaeter wieder und ist noch keine Stunde alt, entsteht sie neu.
    /// </summary>
    Released,
}
