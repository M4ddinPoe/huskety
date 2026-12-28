using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Reminders;
using Huskety.App.Reminders;
using Tmds.DBus.Protocol;

namespace Huskety.App.Desktop.Reminders;

/// <summary>
/// Linux: Systemmeldung ueber <c>org.freedesktop.Notifications.Notify</c> auf der Session-D-Bus. Uebergeben werden app_name
/// "Huskety", der Aufgabentitel als summary, der Listenname als body und expire_timeout -1 (der Dienst entscheidet), ohne Aktionen.
/// Fehlt die Session-D-Bus oder der Dienst, wirft der Aufruf; dann zeigt <see cref="DesktopReminderNotices"/> die Leiste im Fenster.
/// Schreibt keine Inhalte ins Log.
/// </summary>
internal sealed class FreeDesktopReminderNotifier : IReminderNotifier
{
    /// <summary>So lange darf Verbinden und Melden dauern, damit eine haengende D-Bus die Pruefung nicht aufhaelt.</summary>
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    private const string _service = "org.freedesktop.Notifications";
    private const string _path = "/org/freedesktop/Notifications";

    public async Task NotifyAsync(ReminderNoticeDto notice, CancellationToken cancellationToken)
    {
        var content = ReminderNotifications.For(notice);
        var address = DBusAddress.Session
            ?? throw new InvalidOperationException("Keine Session-D-Bus.");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_timeout);
        using var connection = new DBusConnection(address);
        await connection.ConnectAsync().AsTask().WaitAsync(timeout.Token);
        await connection.CallMethodAsync(Notify(connection, content), (message, _) => message.GetBodyReader().ReadUInt32(), null)
            .WaitAsync(timeout.Token);
    }

    private static MessageBuffer Notify(DBusConnection connection, ReminderNotification content)
    {
        using var writer = connection.GetMessageWriter();
        writer.WriteMethodCallHeader(
            destination: _service, path: _path, @interface: _service, member: "Notify", signature: "susssasa{sv}i");
        writer.WriteString("Huskety");
        writer.WriteUInt32(0);
        writer.WriteString(string.Empty);
        writer.WriteString(content.Title);
        writer.WriteString(content.Text);
        writer.WriteArray(Array.Empty<string>());
        writer.WriteDictionaryEnd(writer.WriteDictionaryStart());
        writer.WriteInt32(-1);
        return writer.CreateMessage();
    }
}
