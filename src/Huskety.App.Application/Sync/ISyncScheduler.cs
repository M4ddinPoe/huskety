namespace Huskety.App.Application.Sync;

/// <summary>Startet den Abgleich im Hintergrund. Der Kopf der App ruft <see cref="Start"/> einmal nach dem Start.</summary>
public interface ISyncScheduler
{
    /// <summary>Gleicht sofort ab und danach bei ausstehenden Aenderungen, nach der Rueckkehr der Verbindung und regelmaessig. Weitere Aufrufe tun nichts.</summary>
    void Start();

    /// <summary>
    /// Meldet, ob die App sichtbar ist. Im Hintergrund, minimiert oder bei geschlossenem Fenster (<c>false</c>) ist die
    /// Live-Verbindung zum Server getrennt; zurueck im Vordergrund gleicht die App sofort ab und verbindet sich wieder.
    /// </summary>
    void SetForeground(bool foreground);
}
