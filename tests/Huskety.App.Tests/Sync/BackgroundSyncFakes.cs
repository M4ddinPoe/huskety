using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Reminders;

namespace Huskety.App.Tests.Sync;

/// <summary>Merkt sich jedes Neuplanen in einer gemeinsamen Reihenfolge mit dem Abgleich.</summary>
internal sealed class RecordingAlarms(List<string> order) : IReminderAlarms
{
    public bool ExactAlarmsAllowed => true;

    public int Reschedules { get; private set; }

    public void Start()
    {
        // Nicht gebraucht: der Hintergrundabgleich plant selbst.
    }

    public Task RescheduleAsync(CancellationToken cancellationToken)
    {
        Reschedules++;
        order.Add("plan");
        return Task.CompletedTask;
    }

    public Task FireAsync(Guid taskId, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task CatchUpAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
}

internal sealed class RecordingSyncLog : IBackgroundSyncLog
{
    public List<string> Infos { get; } = [];

    public List<string> Warnings { get; } = [];

    public void Info(string message) => Infos.Add(message);

    public void Warn(string message) => Warnings.Add(message);
}
