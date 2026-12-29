using Android.Content;
using AndroidUri = Android.Net.Uri;

namespace Huskety.App.Android.Reminders;

/// <summary>
/// Die Intents der Alarme. Je Aufgabe unterscheiden sie sich in der Adresse, so ersetzt ein neuer Alarm den alten derselben
/// Aufgabe und laesst sich gezielt aufheben.
/// </summary>
internal static class AlarmIntents
{
    public const string ReminderAction = "de.huskety.app.action.REMINDER";
    public const string ReplanAction = "de.huskety.app.action.REPLAN";
    private const string _scheme = "huskety-reminder";

    public static Intent Reminder(Context context, string taskId)
    {
        var intent = new Intent(context, typeof(ReminderAlarmReceiver));
        intent.SetAction(ReminderAction);
        intent.SetData(AndroidUri.Parse($"{_scheme}://task/{taskId}"));
        return intent;
    }

    public static Intent Replan(Context context)
    {
        var intent = new Intent(context, typeof(ReminderAlarmReceiver));
        intent.SetAction(ReplanAction);
        return intent;
    }

    /// <summary>Die Aufgabe eines Erinnerungsalarms; null bei allem anderen.</summary>
    public static Guid? TaskIdOf(Intent intent) =>
        intent.Action == ReminderAction && intent.Data?.Scheme == _scheme && Guid.TryParse(intent.Data.LastPathSegment, out var id)
            ? id
            : null;
}
