namespace Huskety.Server.Application.Status;

internal sealed class MaintenanceRunLog : IMaintenanceRunLog
{
    private MaintenanceRun? _last;

    public MaintenanceRun? Last => Volatile.Read(ref _last);

    public void Record(MaintenanceRun run) => Volatile.Write(ref _last, run);
}
