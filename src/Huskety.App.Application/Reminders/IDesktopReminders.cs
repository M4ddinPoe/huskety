namespace Huskety.App.Application.Reminders;

/// <summary>
/// Desktop (US-502a): Meldet Erinnerungen, solange die App geoeffnet ist. Gemeldet wird nur, was ab dem Start der App faellig
/// wird, jede Erinnerung je Geraet nur einmal. Nach dem Schliessen laeuft nichts weiter.
/// </summary>
public interface IDesktopReminders
{
    /// <summary>Prueft sofort und danach jede Minute. Weitere Aufrufe tun nichts.</summary>
    void Start();
}
