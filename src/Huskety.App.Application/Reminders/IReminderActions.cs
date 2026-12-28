namespace Huskety.App.Application.Reminders;

/// <summary>Aktionen aus der Meldung einer Erinnerung heraus, ohne dass die Oberflaeche geoeffnet wird.</summary>
public interface IReminderActions
{
    /// <summary>
    /// Hakt die Aufgabe ueber den normalen Use Case ab und stoesst danach den Abgleich an. Liefert falsch, wenn die Aufgabe
    /// oder ihre Liste inzwischen geloescht ist; dann bleibt alles, wie es ist. Ohne Server oder Netz bleibt die Aenderung
    /// lokal gespeichert und geht mit dem naechsten Abgleich hinaus; ebenso, wenn <paramref name="cancellationToken"/> den
    /// Abgleich abbricht.
    /// </summary>
    /// <param name="taskId">Die Aufgabe der Meldung.</param>
    /// <param name="settled">
    /// Wird aufgerufen, sobald die Aufgabe lokal abgehakt ist oder es sie nicht mehr gibt, noch vor dem Abgleich: Die Meldung
    /// kann dann verschwinden. Schlaegt das Speichern fehl, wird sie nicht aufgerufen.
    /// </param>
    /// <param name="cancellationToken">Bricht Speichern oder Abgleich ab.</param>
    Task<bool> CompleteAsync(Guid taskId, Action settled, CancellationToken cancellationToken);
}
