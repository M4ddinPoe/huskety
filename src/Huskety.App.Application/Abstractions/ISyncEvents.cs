namespace Huskety.App.Application.Abstractions;

/// <summary>Die Live-Aktualisierung des Servers (Server-Sent Events unter <c>/api/v1/events</c>, US-408).</summary>
public interface ISyncEvents
{
    /// <summary>
    /// Haelt die Verbindung offen und ruft <paramref name="onChanges"/> mit jeder gemeldeten Nummer auf ("Aenderungen bis
    /// Nummer X"), zuerst mit dem aktuellen Stand. Kehrt zurueck, wenn die Verbindung endet: <see cref="ApiFailure.None"/>,
    /// wenn der Server den Strom regulaer beendet hat, sonst mit dem Grund. Fehler kommen nie als Ausnahme, ein Abbruch
    /// ueber <paramref name="cancellationToken"/> schon.
    /// </summary>
    Task<ApiFailure> ListenAsync(Uri server, string token, Func<long, Task> onChanges, CancellationToken cancellationToken);
}
