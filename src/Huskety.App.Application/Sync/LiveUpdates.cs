using Huskety.App.Application.Abstractions;

namespace Huskety.App.Application.Sync;

/// <summary>
/// Live-Aktualisierung (US-408): haelt die Verbindung zu den Ereignissen des Servers und gleicht ab, sobald er Aenderungen
/// meldet, die noch nicht abgeholt sind. Nach einem Abbruch verbindet sie sich nach 1, 2, 4 ... hoechstens 60 Sekunden neu;
/// war die Verbindung zuvor aufgebaut, beginnt die Folge wieder bei 1 Sekunde.
/// </summary>
internal sealed class LiveUpdates(ISyncEvents events, ISyncCredentials credentials, ISyncStore store, ISyncService sync, TimeProvider time)
    : IDisposable
{
    private static readonly TimeSpan _firstRetry = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan _maxRetry = TimeSpan.FromSeconds(60);

    private readonly Lock _lock = new();
    private CancellationTokenSource? _connection;

    /// <summary>Der laufende Verbindungsversuch samt Wiederverbinden; fuer Tests.</summary>
    public Task Running { get; private set; } = Task.CompletedTask;

    /// <summary>Verbindet (neu); eine bestehende Verbindung wird vorher getrennt, die Wartezeit beginnt wieder bei 1 Sekunde.</summary>
    public void Connect()
    {
        lock (_lock)
        {
            _connection?.Cancel();
            _connection = new CancellationTokenSource();
            Running = RunAsync(_connection);
        }
    }

    /// <summary>Trennt die Verbindung, etwa im Hintergrund oder bei geschlossenem Fenster.</summary>
    public void Disconnect()
    {
        lock (_lock)
        {
            _connection?.Cancel();
            _connection = null;
        }
    }

    public void Dispose() => Disconnect();

    private async Task RunAsync(CancellationTokenSource source)
    {
        var token = source.Token;
        try
        {
            await Task.Yield();
            var retry = _firstRetry;
            while (await ListenOnceAsync(token) is { } connected)
            {
                retry = connected ? _firstRetry : retry;
                await Task.Delay(retry, time, token);
                retry = TimeSpan.FromTicks(Math.Min(retry.Ticks * 2, _maxRetry.Ticks));
            }
        }
        catch (OperationCanceledException)
        {
            // Getrennt.
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Lesefehler der Zugangsdaten: Die Verbindung bleibt bis zum naechsten Verbinden getrennt, der Abgleich laeuft weiter.
        }
        finally
        {
            // Unter der Sperre: Connect/Disconnect duerfen eine entsorgte Quelle nicht mehr abbrechen.
            lock (_lock)
            {
                if (_connection == source)
                {
                    _connection = null;
                }

                source.Dispose();
            }
        }
    }

    /// <summary>Eine Verbindung bis zu ihrem Ende. Liefert, ob sie aufgebaut war; <c>null</c> heisst: nicht neu verbinden.</summary>
    private async Task<bool?> ListenOnceAsync(CancellationToken cancellationToken)
    {
        // Ohne Konto oder mit abgelaufener Anmeldung: Erst eine neue Anmeldung verbindet wieder (siehe SyncScheduler).
        if (await credentials.GetAsync(cancellationToken) is not { } current)
        {
            return null;
        }

        var connected = false;
        var failure = await events.ListenAsync(
            current.Server,
            current.Token,
            upTo =>
            {
                connected = true;
                return OnChangesAsync(current, upTo, cancellationToken);
            },
            cancellationToken);
        if (failure is ApiFailure.Unauthorized or ApiFailure.PasswordChangeRequired)
        {
            // Der Abgleich bekommt dieselbe Antwort und meldet die abgelaufene Anmeldung.
            await sync.SyncNowAsync(cancellationToken);
            return null;
        }

        return connected;
    }

    private async Task OnChangesAsync(SyncCredentials current, long upTo, CancellationToken cancellationToken)
    {
        try
        {
            if ((await store.GetCheckpointAsync(current.Key, cancellationToken)).Cursor < upTo)
            {
                await sync.SyncNowAsync(cancellationToken);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Lesefehler der lokalen Datenbank: Der regelmaessige Abgleich holt die Aenderungen nach.
        }
    }
}
