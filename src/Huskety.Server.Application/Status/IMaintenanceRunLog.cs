namespace Huskety.Server.Application.Status;

/// <summary>Merkt sich den letzten Lauf der Aufraeumarbeit, nur im Speicher und nur seit dem Start des Servers.</summary>
public interface IMaintenanceRunLog
{
    /// <summary><c>null</c>, solange seit dem Start kein Lauf beendet wurde.</summary>
    MaintenanceRun? Last { get; }

    void Record(MaintenanceRun run);
}
