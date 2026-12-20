namespace Huskety.App.ViewModels.Tasks;

/// <summary>
/// Zaehlt laufende und beendete Aenderungen (Anlegen, Umbenennen, Abhaken, Loeschen), damit eine
/// parallel gestartete Ladung erkennt, dass ihr Ergebnis veraltet sein kann.
/// </summary>
internal sealed class TaskMutationTracker
{
    /// <summary>Waechst bei jedem Start und jedem Ende einer Aenderung.</summary>
    public int Version { get; private set; }

    public int Pending { get; private set; }

    /// <summary>Wahr, wenn eine Ladung uebernommen wurde, waehrend noch Aenderungen liefen.</summary>
    public bool ReloadNeeded { get; set; }

    public void Started()
    {
        Pending++;
        Version++;
    }

    public void Finished()
    {
        Pending--;
        Version++;
    }
}
