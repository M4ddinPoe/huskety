using Android.App;
using Android.Content;
using AndroidUri = Android.Net.Uri;

namespace Huskety.App.Android.Reminders;

/// <summary>
/// Die Intents der Erinnerungsmeldungen: Antippen oeffnet die Aufgabe, "Erledigt" hakt sie im Hintergrund ab. Je Aufgabe
/// unterscheiden sie sich in der Adresse, so gehoert jede Aktion genau zu ihrer Meldung.
/// </summary>
internal static class NotificationIntents
{
    public const string OpenAction = "de.huskety.app.action.OPEN_TASK";
    public const string DoneAction = "de.huskety.app.action.REMINDER_DONE";

    /// <summary>Alle Meldungen tragen dieselbe Nummer; unterschieden werden sie ueber <see cref="Tag"/>.</summary>
    public const int NotificationId = 1;

    private const string _scheme = "huskety-task";
    private const string _listExtra = "de.huskety.app.extra.LIST_ID";

    public static string Tag(Guid taskId) => "reminder:" + taskId.ToString("D");

    public static PendingIntent Open(Context context, Guid taskId, Guid listId)
    {
        var intent = new Intent(context, typeof(MainActivity));
        intent.SetAction(OpenAction);
        intent.SetData(AddressOf(taskId));
        intent.PutExtra(_listExtra, listId.ToString("D"));
        intent.AddFlags(ActivityFlags.NewTask | ActivityFlags.ClearTop | ActivityFlags.SingleTop);
        return PendingIntent.GetActivity(context, 0, intent, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)
            ?? throw new InvalidOperationException("Die Meldung liess sich nicht anlegen.");
    }

    public static PendingIntent Done(Context context, Guid taskId)
    {
        var intent = new Intent(context, typeof(ReminderActionReceiver));
        intent.SetAction(DoneAction);
        intent.SetData(AddressOf(taskId));
        return PendingIntent.GetBroadcast(context, 0, intent, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)
            ?? throw new InvalidOperationException("Die Meldung liess sich nicht anlegen.");
    }

    /// <summary>
    /// Liste und Aufgabe, die das Antippen einer Meldung oeffnen soll; null bei allem anderen. Ein Start aus der Liste der
    /// letzten Apps liefert denselben Intent noch einmal, der oeffnet nichts erneut.
    /// </summary>
    public static (Guid ListId, Guid TaskId)? OpenTargetOf(Intent? intent)
    {
        if (intent is not { Action: OpenAction } || (intent.Flags & ActivityFlags.LaunchedFromHistory) != 0)
        {
            return null;
        }

        return TaskIdOf(intent) is { } taskId && Guid.TryParse(intent.GetStringExtra(_listExtra), out var listId)
            ? (listId, taskId)
            : null;
    }

    /// <summary>Die Aufgabe der Aktion "Erledigt"; null bei allem anderen.</summary>
    public static Guid? DoneTaskIdOf(Intent intent) => intent.Action == DoneAction ? TaskIdOf(intent) : null;

    private static AndroidUri? AddressOf(Guid taskId) => AndroidUri.Parse($"{_scheme}://task/{taskId:D}");

    private static Guid? TaskIdOf(Intent intent) =>
        intent.Data?.Scheme == _scheme && Guid.TryParse(intent.Data.LastPathSegment, out var id) ? id : null;
}
