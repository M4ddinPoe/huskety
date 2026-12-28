using Android.Content;

namespace Huskety.App.Android.Reminders;

/// <summary>Empfaengt die eigenen Alarme: Erinnerung faellig oder Zeit zum erneuten Planen. Nur fuer die App selbst erreichbar.</summary>
[BroadcastReceiver(Enabled = true, Exported = false)]
public sealed class ReminderAlarmReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (intent is null || ReceiverWork.Alarms() is not { } alarms)
        {
            return;
        }

        if (AlarmIntents.TaskIdOf(intent) is { } taskId)
        {
            ReceiverWork.Run(GoAsync(), token => alarms.FireAsync(taskId, token));
        }
        else if (intent.Action == AlarmIntents.ReplanAction)
        {
            ReceiverWork.Run(GoAsync(), alarms.RescheduleAsync);
        }
    }
}
