namespace Huskety.App.Application.Reminders;

/// <summary>
/// Haelt die Alarme des Geraets passend zu den Erinnerungen (Android). Neu geplant wird beim Start, nach jeder lokalen
/// Datenaenderung, nach dem Abgleich und auf Anstoss des Kopfes (Neustart des Geraets, Uhrzeit oder Zeitzone geaendert).
/// Erledigte, geloeschte oder geaenderte Aufgaben verlieren dabei ihren alten Alarm.
/// </summary>
public interface IReminderAlarms
{
    /// <summary>Falsch, wenn das Geraet nur ungenaue Alarme erlaubt; die Einstellungen zeigen dann einen Hinweis.</summary>
    bool ExactAlarmsAllowed { get; }

    /// <summary>Plant sofort und danach nach jeder lokalen Datenaenderung und jedem Abgleich neu. Weitere Aufrufe tun nichts.</summary>
    void Start();

    /// <summary>Plant jetzt neu. Kommen waehrenddessen weitere Anstoesse, wird danach genau noch einmal geplant.</summary>
    Task RescheduleAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Der Alarm fuer <paramref name="taskId"/> hat ausgeloest: Ist die Erinnerung noch offen und faellig, wird sie gemeldet.
    /// Danach wird neu geplant.
    /// </summary>
    Task FireAsync(Guid taskId, CancellationToken cancellationToken);

    /// <summary>
    /// Nach dem Einschalten des Geraets: meldet die Erinnerungen der letzten 24 Stunden, deren Alarm noch gesetzt war und
    /// daher nicht ausgeloest hat. Bereits gemeldete erscheinen nicht noch einmal. Danach wird neu geplant.
    /// </summary>
    Task CatchUpAsync(CancellationToken cancellationToken);
}
