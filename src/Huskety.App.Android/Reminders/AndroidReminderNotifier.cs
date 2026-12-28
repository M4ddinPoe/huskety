using Android.Content;
using AndroidX.Core.App;
using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Reminders;
using Huskety.App.Reminders;

namespace Huskety.App.Android.Reminders;

/// <summary>
/// Zeigt Erinnerungen im Kanal "Erinnerungen": Aufgabentitel, Listenname und die Aktion "Erledigt". Ohne Erlaubnis fuer
/// Meldungen zeigt Android nichts; dann wird auch nichts versucht. Schreibt keine Inhalte ins Log.
/// </summary>
internal sealed class AndroidReminderNotifier(Context context) : IReminderNotifier
{
    public Task NotifyAsync(ReminderNoticeDto notice, CancellationToken cancellationToken)
    {
        var manager = NotificationManagerCompat.From(context);
        if (manager is null || !manager.AreNotificationsEnabled())
        {
            return Task.CompletedTask;
        }

        // Legt den Kanal an oder passt Name und Beschreibung an die aktuelle Sprache an; die Einstellungen des Nutzers bleiben.
        manager.CreateNotificationChannel(Channel());
        var content = ReminderNotifications.For(notice);
        var builder = new NotificationCompat.Builder(context, ReminderNotifications.ChannelId);
        builder.SetSmallIcon(Resource.Drawable.ic_stat_reminder);
        builder.SetContentTitle(content.Title);
        builder.SetContentText(content.Text);
        builder.SetCategory(NotificationCompat.CategoryReminder);
        builder.SetPriority(NotificationCompat.PriorityHigh);
        builder.SetAutoCancel(true);
        builder.SetContentIntent(NotificationIntents.Open(context, content.TaskId, content.ListId));
        builder.AddAction(0, content.DoneAction, NotificationIntents.Done(context, content.TaskId));
        try
        {
            manager.Notify(NotificationIntents.Tag(content.TaskId), NotificationIntents.NotificationId, builder.Build());
        }
        catch (Java.Lang.SecurityException)
        {
            // Erlaubnis gerade entzogen: Android zeigt dann ohnehin nichts, die Aufgabe bleibt unveraendert.
        }

        return Task.CompletedTask;
    }

    private static NotificationChannelCompat Channel()
    {
        var channel = new NotificationChannelCompat.Builder(ReminderNotifications.ChannelId, NotificationManagerCompat.ImportanceHigh);
        channel.SetName(ReminderNotifications.ChannelName);
        channel.SetDescription(ReminderNotifications.ChannelDescription);
        return channel.Build() ?? throw new InvalidOperationException("Der Kanal liess sich nicht anlegen.");
    }
}
