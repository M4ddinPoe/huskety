namespace Huskety.App.Application.Sync;

/// <summary>Startet den Abgleich im Hintergrund. Der Kopf der App ruft <see cref="Start"/> einmal nach dem Start.</summary>
public interface ISyncScheduler
{
    /// <summary>Gleicht sofort ab und danach bei ausstehenden Aenderungen, nach der Rueckkehr der Verbindung und regelmaessig. Weitere Aufrufe tun nichts.</summary>
    void Start();
}
