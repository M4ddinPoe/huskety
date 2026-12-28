using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Sync;

namespace Huskety.App.Application.Reminders;

internal sealed class ReminderAlarms : IReminderAlarms, IDisposable
{
    /// <summary>Hoechstens so viele Erinnerungsalarme gleichzeitig; Android begrenzt die Alarme je App (500).</summary>
    public const int MaxAlarms = 100;

    /// <summary>So oft plant der Alarm zum erneuten Planen spaetestens neu, auch wenn die App nicht gestartet wird.</summary>
    public static readonly TimeSpan ReplanEvery = TimeSpan.FromDays(1);

    private readonly IReminderPlanner _planner;
    private readonly IAlarmScheduler _alarms;
    private readonly ReminderNotices _notices;
    private readonly ISyncService _sync;
    private readonly LocalDataSignal _signal;
    private readonly TimeProvider _time;
    private readonly SemaphoreSlim _running = new(1, 1);
    private readonly CancellationTokenSource _cancellation = new();
    private int _requested;
    private int _started;
    private int _disposed;

    public ReminderAlarms(
        IReminderPlanner planner, IAlarmScheduler alarms, ReminderNotices notices, ISyncService sync, LocalDataSignal signal, TimeProvider time)
    {
        _planner = planner;
        _alarms = alarms;
        _notices = notices;
        _sync = sync;
        _signal = signal;
        _time = time;
    }

    public bool ExactAlarmsAllowed => _alarms.CanScheduleExact;

    /// <summary>Laeuft der zuletzt angestossene Plan im Hintergrund, ist er hier abzuwarten (fuer Tests).</summary>
    internal Task Background { get; private set; } = Task.CompletedTask;

    public void Start()
    {
        if (Interlocked.Exchange(ref _started, 1) == 1)
        {
            return;
        }

        _signal.Changed += OnChanged;
        _sync.RemoteChangesApplied += OnChanged;
        _sync.Discarded += OnDiscarded;
        RequestInBackground();
    }

    public async Task RescheduleAsync(CancellationToken cancellationToken)
    {
        Volatile.Write(ref _requested, 1);
        await _running.WaitAsync(cancellationToken);
        try
        {
            // Wer die Sperre haelt, plant, solange Anstoesse da sind; ein Aufrufer, der hier wartet, ist danach schon beruecksichtigt.
            while (Interlocked.Exchange(ref _requested, 0) == 1)
            {
                await PlanOnceAsync(cancellationToken);
            }
        }
        finally
        {
            _running.Release();
        }
    }

    public Task FireAsync(Guid taskId, CancellationToken cancellationToken) =>
        NotifyThenRescheduleAsync(reminder => reminder.TaskId == taskId, cancellationToken);

    public Task CatchUpAsync(CancellationToken cancellationToken)
    {
        // Ausgeloeste Alarme hat der Plan danach schon entfernt; uebrig sind die, die das ausgeschaltete Geraet verpasst hat.
        var pending = _alarms.ScheduledTaskIds.ToHashSet();
        return NotifyThenRescheduleAsync(reminder => pending.Contains(reminder.TaskId), cancellationToken);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 1)
        {
            return;
        }

        _signal.Changed -= OnChanged;
        _sync.RemoteChangesApplied -= OnChanged;
        _sync.Discarded -= OnDiscarded;
        _cancellation.Cancel();
        _cancellation.Dispose();
        _running.Dispose();
    }

    /// <summary>Meldet die faelligen Erinnerungen, die <paramref name="due"/> auswaehlt; neu geplant wird auch, wenn das Melden scheitert.</summary>
    private async Task NotifyThenRescheduleAsync(Func<PlannedReminderDto, bool> due, CancellationToken cancellationToken)
    {
        try
        {
            var missed = await _planner.GetMissedAsync(MissedReminderWindows.Android, cancellationToken);
            await _notices.NotifyAsync(missed.Where(due).ToList(), cancellationToken);
        }
        finally
        {
            await RescheduleAsync(cancellationToken);
        }
    }

    private async Task PlanOnceAsync(CancellationToken cancellationToken)
    {
        var upcoming = await _planner.GetUpcomingAsync(cancellationToken);
        var chosen = upcoming.Take(MaxAlarms).ToList();
        var replanAt = _time.GetUtcNow() + ReplanEvery;
        if (upcoming.Count > MaxAlarms && chosen[^1].At < replanAt)
        {
            // Zu viele Erinnerungen: Mit dem letzten gesetzten Alarm wird neu geplant, damit die naechsten nachruecken.
            replanAt = chosen[^1].At;
        }

        await _alarms.ReplaceAsync(new AlarmPlan(chosen, replanAt), cancellationToken);
    }

    private void OnChanged(object? sender, EventArgs e) => RequestInBackground();

    private void OnDiscarded(object? sender, IReadOnlyList<SyncRejection> e) => RequestInBackground();

    /// <summary>
    /// Eigener Thread, weil SQLite und der AlarmManager synchron arbeiten: Sonst liefe das Planen im Schreibvorgang der Oberflaeche mit.
    /// </summary>
    private void RequestInBackground() => Background = Task.Run(RunInBackgroundAsync);

    private async Task RunInBackgroundAsync()
    {
        try
        {
            await RescheduleAsync(_cancellation.Token);
        }
        catch (OperationCanceledException)
        {
            // App-Ende.
        }
        catch (ObjectDisposedException)
        {
            // Dienste wurden neu gebaut (Sprachwechsel); der neue Dienst plant selbst.
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Lesefehler der lokalen Datenbank oder abgelehnter Alarm: der naechste Anstoss plant erneut, spaetestens der Alarm zum Neuplanen.
        }
    }
}
