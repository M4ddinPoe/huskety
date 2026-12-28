using Huskety.App.Application.Abstractions;

namespace Huskety.App.Application.Reminders;

/// <summary>
/// Prueft beim Start und danach jede Minute, welche Erinnerungen seit dem Start der App faellig wurden, und meldet die, die
/// dieses Geraet noch nicht gemeldet hat. Erst melden, dann merken: Scheitert das Merken, kommt eine Meldung lieber doppelt,
/// als dass sie verloren geht. Nach Ruhezustand oder Standby meldet die naechste Pruefung alles, was seitdem faellig wurde.
/// </summary>
internal sealed class DesktopReminderLoop : IDesktopReminders, IDisposable
{
    /// <summary>So oft wird geprueft.</summary>
    public static readonly TimeSpan CheckEvery = TimeSpan.FromMinutes(1);

    /// <summary>
    /// So lange bleibt eine Meldung gemerkt. Der gepruefte Zeitraum ist nie laenger, damit nichts erneut gemeldet wird,
    /// dessen Eintrag schon entfernt ist.
    /// </summary>
    public static readonly TimeSpan KeepShownFor = TimeSpan.FromDays(30);

    private readonly IReminderPlanner _planner;
    private readonly ReminderNotices _notices;
    private readonly IShownReminderStore _shown;
    private readonly DateTimeOffset _startedAt;
    private readonly TimeProvider _time;
    private readonly CancellationTokenSource _cancellation = new();
    private ITimer? _timer;
    private int _busy;
    private int _started;
    private int _disposed;

    public DesktopReminderLoop(
        IReminderPlanner planner, ReminderNotices notices, IShownReminderStore shown, DesktopReminderStart start, TimeProvider time)
    {
        _planner = planner;
        _notices = notices;
        _shown = shown;
        _startedAt = start.StartedAt;
        _time = time;
    }

    /// <summary>Die zuletzt angestossene Pruefung im Hintergrund (fuer Tests).</summary>
    internal Task Background { get; private set; } = Task.CompletedTask;

    public void Start()
    {
        if (Volatile.Read(ref _disposed) == 1 || Interlocked.Exchange(ref _started, 1) == 1)
        {
            return;
        }

        _timer = _time.CreateTimer(_ => RequestInBackground(), null, CheckEvery, CheckEvery);
        RequestInBackground();
    }

    /// <summary>Eine Pruefung: faellige Erinnerungen seit dem Start lesen, schon gemeldete auslassen, den Rest melden und merken.</summary>
    internal async Task CheckAsync(CancellationToken cancellationToken)
    {
        var now = _time.GetUtcNow();
        await _shown.RemoveShownBeforeAsync(now - KeepShownFor, cancellationToken);
        var due = await _planner.GetMissedAsync(Window(now), cancellationToken);
        if (due.Count == 0)
        {
            return;
        }

        var shown = await _shown.FindAsync(due.Select(ShownReminder.Of).ToList(), cancellationToken);
        var fresh = due.Where(reminder => !shown.Contains(ShownReminder.Of(reminder))).ToList();
        var delivery = await _notices.DeliverAsync(fresh, cancellationToken);
        if (delivery.Delivered.Count > 0)
        {
            await _shown.AddAsync(delivery.Delivered.Select(ShownReminder.Of).ToList(), now, cancellationToken);
        }

        if (delivery.FirstFailure is { } failure)
        {
            throw new InvalidOperationException("Eine Erinnerung liess sich nicht melden.", failure);
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 1)
        {
            return;
        }

        _timer?.Dispose();
        _cancellation.Cancel();
        _cancellation.Dispose();
    }

    /// <summary>Seit dem Start, hoechstens <see cref="KeepShownFor"/>; geht die Uhr zurueck, nichts.</summary>
    private TimeSpan Window(DateTimeOffset now)
    {
        var sinceStart = now - _startedAt;
        if (sinceStart < TimeSpan.Zero)
        {
            return TimeSpan.Zero;
        }

        return sinceStart < KeepShownFor ? sinceStart : KeepShownFor;
    }

    /// <summary>Laeuft noch eine Pruefung, entfaellt diese; die naechste deckt den Zeitraum mit ab.</summary>
    private void RequestInBackground()
    {
        if (Volatile.Read(ref _disposed) == 1 || Interlocked.Exchange(ref _busy, 1) == 1)
        {
            return;
        }

        Background = Task.Run(RunInBackgroundAsync);
    }

    private async Task RunInBackgroundAsync()
    {
        try
        {
            await CheckAsync(_cancellation.Token);
        }
        catch (OperationCanceledException)
        {
            // App-Ende oder Neuaufbau der Dienste.
        }
        catch (ObjectDisposedException)
        {
            // Dienste wurden neu gebaut (Sprachwechsel); die neue Schleife prueft selbst.
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Lesefehler oder abgelehnte Meldung: Die naechste Pruefung versucht alles noch nicht Gemerkte erneut.
        }
        finally
        {
            Volatile.Write(ref _busy, 0);
        }
    }
}
