using Android.App;
using Android.Content;

namespace Huskety.App.Android.Reminders;

/// <summary>
/// Plant die Alarme neu, wenn das System sie verworfen hat oder ihre Zeitpunkte nicht mehr stimmen: nach dem Neustart des Geraets,
/// nach einem Update der App, wenn Uhrzeit oder Zeitzone geaendert wurden und wenn sich die Berechtigung fuer genaue Alarme aendert.
/// </summary>
[BroadcastReceiver(Enabled = true, Exported = true)]
[IntentFilter([
    Intent.ActionBootCompleted,
    Intent.ActionTimeChanged,
    Intent.ActionTimezoneChanged,
    Intent.ActionMyPackageReplaced,
    _exactAlarmPermissionChanged])]
public sealed class RescheduleReceiver : BroadcastReceiver
{
    /// <summary><c>AlarmManager.ACTION_SCHEDULE_EXACT_ALARM_PERMISSION_STATE_CHANGED</c>, ab Android 12.</summary>
    private const string _exactAlarmPermissionChanged = "android.app.action.SCHEDULE_EXACT_ALARM_PERMISSION_STATE_CHANGED";

    private static readonly HashSet<string> _actions =
    [
        Intent.ActionBootCompleted,
        Intent.ActionTimeChanged,
        Intent.ActionTimezoneChanged,
        Intent.ActionMyPackageReplaced,
        _exactAlarmPermissionChanged,
    ];

    public override void OnReceive(Context? context, Intent? intent)
    {
        // Andere Apps koennen einen exportierten Empfaenger direkt ansprechen; nur die Ereignisse des Systems zaehlen.
        if (intent?.Action is not { } action || !_actions.Contains(action) || ReceiverWork.Alarms() is not { } alarms)
        {
            return;
        }

        if (action is Intent.ActionTimeChanged or Intent.ActionTimezoneChanged)
        {
            // Die Erinnerung ist Wanduhrzeit: 9 Uhr bleibt 9 Uhr, in der neuen Zeitzone.
            TimeZoneInfo.ClearCachedData();
        }

        // Nach dem Einschalten erscheinen zuerst die verpassten Erinnerungen der letzten 24 Stunden (US-501c).
        ReceiverWork.Run(GoAsync(), action == Intent.ActionBootCompleted ? alarms.CatchUpAsync : alarms.RescheduleAsync);
    }
}
