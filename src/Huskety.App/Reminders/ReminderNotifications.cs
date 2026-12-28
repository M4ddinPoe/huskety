using Huskety.App.Application.Reminders;
using Huskety.App.Resources;

namespace Huskety.App.Reminders;

/// <summary>Baut den Inhalt der Erinnerungsmeldung: Aufgabentitel als Ueberschrift, darunter der Name der Liste.</summary>
public static class ReminderNotifications
{
    /// <summary>Kennung des Kanals "Erinnerungen"; bleibt fest, auch wenn sich die Sprache aendert.</summary>
    public const string ChannelId = "reminders";

    public static string ChannelName => Strings.ReminderChannelName;

    public static string ChannelDescription => Strings.ReminderChannelDescription;

    public static ReminderNotification For(ReminderNoticeDto notice)
    {
        ArgumentNullException.ThrowIfNull(notice);
        var listName = notice.IsInbox ? Strings.Inbox : notice.ListName;
        return new ReminderNotification(notice.TaskId, notice.ListId, notice.Title, listName, Strings.ReminderNotificationDone);
    }
}
