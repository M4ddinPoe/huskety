using Huskety.App.Application.Abstractions;

namespace Huskety.App.Tests.Reminders;

/// <summary>Zaehlt, wie oft nach der Erlaubnis fuer Meldungen gefragt wurde.</summary>
internal sealed class CountingPermission : INotificationPermission
{
    public int Requests { get; private set; }

    public void RequestOnce() => Requests++;
}
