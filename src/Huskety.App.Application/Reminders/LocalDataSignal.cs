namespace Huskety.App.Application.Reminders;

/// <summary>Meldet, dass Aufgaben oder Listen lokal gespeichert wurden (siehe <see cref="SignalingTaskRepository"/>).</summary>
internal sealed class LocalDataSignal
{
    public event EventHandler? Changed;

    public void Raise() => Changed?.Invoke(this, EventArgs.Empty);
}
