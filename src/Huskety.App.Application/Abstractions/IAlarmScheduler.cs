using Huskety.App.Application.Reminders;

namespace Huskety.App.Application.Abstractions;

/// <summary>Die Alarme des Betriebssystems (Android: AlarmManager). Sie loesen auch bei geschlossener App und ohne Netz aus.</summary>
public interface IAlarmScheduler
{
    /// <summary>Falsch, wenn genaue Alarme nicht erlaubt sind (Android: Berechtigung SCHEDULE_EXACT_ALARM fehlt); dann sind sie ungenau.</summary>
    bool CanScheduleExact { get; }

    /// <summary>
    /// Die Aufgaben, deren Erinnerungsalarm zuletzt gesetzt und seitdem nicht durch einen neuen Plan ersetzt wurde. Bleibt
    /// ueber einen Neustart des Geraets erhalten; so zeigt sich danach, welche Alarme im ausgeschalteten Zustand verpasst wurden.
    /// </summary>
    IReadOnlyCollection<Guid> ScheduledTaskIds { get; }

    /// <summary>
    /// Setzt genau die Alarme aus <paramref name="plan"/> und hebt alle anderen bisher gesetzten Erinnerungsalarme auf.
    /// Ein Alarm fuer eine Aufgabe, die schon einen hat, ersetzt den alten.
    /// </summary>
    Task ReplaceAsync(AlarmPlan plan, CancellationToken cancellationToken);
}
