using Android.Content;
using AndroidX.Core.App;
using Huskety.App.Application.Reminders;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.App.Android.Reminders;

/// <summary>
/// Die Aktion "Erledigt" einer Erinnerungsmeldung: hakt die Aufgabe ab, ohne die App zu oeffnen, und gleicht danach ab.
/// Nur fuer die App selbst erreichbar.
/// </summary>
[BroadcastReceiver(Enabled = true, Exported = false)]
public sealed class ReminderActionReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null || intent is null || NotificationIntents.DoneTaskIdOf(intent) is not { } taskId
            || AppServices.Provider?.GetService<IReminderActions>() is not { } actions)
        {
            return;
        }

        var notifications = NotificationManagerCompat.From(context);
        ReceiverWork.Run(
            GoAsync(),
            token => actions.CompleteAsync(
                taskId,
                () => notifications?.Cancel(NotificationIntents.Tag(taskId), NotificationIntents.NotificationId),
                token));
    }
}
