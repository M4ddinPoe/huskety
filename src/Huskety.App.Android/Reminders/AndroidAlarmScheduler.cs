using Android.App;
using Android.Content;
using Android.Runtime;
using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Reminders;

namespace Huskety.App.Android.Reminders;

/// <summary>
/// Alarme ueber den AlarmManager. Genau mit <c>setExactAndAllowWhileIdle</c>, ohne Berechtigung SCHEDULE_EXACT_ALARM ungenau mit
/// <c>setAndAllowWhileIdle</c>. Welche Aufgaben einen Alarm haben, steht in den SharedPreferences, damit alte Alarme auch nach
/// einem Neustart der App aufgehoben werden koennen.
/// </summary>
internal sealed class AndroidAlarmScheduler(Context context) : IAlarmScheduler
{
    private const string _preferencesName = "huskety.reminders";
    private const string _scheduledKey = "scheduled";

    public bool CanScheduleExact
    {
        get
        {
            if (OperatingSystem.IsAndroidVersionAtLeast(31))
            {
                return Alarms.CanScheduleExactAlarms();
            }

            return true;
        }
    }

    public IReadOnlyCollection<Guid> ScheduledTaskIds =>
        LoadScheduled().Select(id => Guid.TryParse(id, out var taskId) ? taskId : Guid.Empty).Where(id => id != Guid.Empty).ToList();

    private AlarmManager Alarms =>
        context.GetSystemService(Context.AlarmService).JavaCast<AlarmManager>()
        ?? throw new InvalidOperationException("Der AlarmManager ist nicht verfuegbar.");

    private ISharedPreferences Preferences =>
        context.GetSharedPreferences(_preferencesName, FileCreationMode.Private)
        ?? throw new InvalidOperationException("Die Einstellungen der Erinnerungen sind nicht verfuegbar.");

    public Task ReplaceAsync(AlarmPlan plan, CancellationToken cancellationToken)
    {
        var alarms = Alarms;
        var exact = CanScheduleExact;
        var previous = LoadScheduled();
        var wanted = plan.Reminders.Select(reminder => reminder.TaskId.ToString("D")).ToHashSet(StringComparer.Ordinal);

        // Erst alle merken, die gleich gesetzt sind; bricht der Vorgang ab, hebt der naechste Lauf die uebrigen auf.
        SaveScheduled(previous.Union(wanted));
        foreach (var stale in previous.Where(id => !wanted.Contains(id)))
        {
            Cancel(alarms, AlarmIntents.Reminder(context, stale));
        }

        foreach (var reminder in plan.Reminders)
        {
            Set(alarms, AlarmIntents.Reminder(context, reminder.TaskId.ToString("D")), reminder.At, exact);
        }

        Set(alarms, AlarmIntents.Replan(context), plan.ReplanAt, exact: false);
        SaveScheduled(wanted);
        return Task.CompletedTask;
    }

    private void Set(AlarmManager alarms, Intent intent, DateTimeOffset at, bool exact)
    {
        var pending = PendingIntent.GetBroadcast(
            context, 0, intent, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)
            ?? throw new InvalidOperationException("Der Alarm liess sich nicht anlegen.");
        var millis = at.ToUnixTimeMilliseconds();
        if (exact)
        {
            try
            {
                alarms.SetExactAndAllowWhileIdle(AlarmType.RtcWakeup, millis, pending);
                return;
            }
            catch (Java.Lang.SecurityException)
            {
                // Berechtigung gerade entzogen: der Alarm wird ungenau gesetzt.
            }
        }

        alarms.SetAndAllowWhileIdle(AlarmType.RtcWakeup, millis, pending);
    }

    private void Cancel(AlarmManager alarms, Intent intent)
    {
        var pending = PendingIntent.GetBroadcast(context, 0, intent, PendingIntentFlags.NoCreate | PendingIntentFlags.Immutable);
        if (pending is null)
        {
            return;
        }

        alarms.Cancel(pending);
        pending.Cancel();
    }

    private HashSet<string> LoadScheduled() =>
        new(Preferences.GetStringSet(_scheduledKey, null) ?? [], StringComparer.Ordinal);

    private void SaveScheduled(IEnumerable<string> taskIds)
    {
        using var editor = Preferences.Edit()
            ?? throw new InvalidOperationException("Die Einstellungen der Erinnerungen lassen sich nicht schreiben.");
        editor.PutStringSet(_scheduledKey, taskIds.ToList());
        editor.Commit();
    }
}
