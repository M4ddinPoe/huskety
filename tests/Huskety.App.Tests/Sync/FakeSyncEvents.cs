using System.Collections.Concurrent;
using Huskety.App.Application.Abstractions;

namespace Huskety.App.Tests.Sync;

/// <summary>Ereignisstrom zum Steuern: Jede Verbindung fuehrt den naechsten Ablauf aus, danach immer den letzten.</summary>
internal sealed class FakeSyncEvents : ISyncEvents
{
    private readonly ConcurrentQueue<Func<Func<long, Task>, CancellationToken, Task<ApiFailure>>> _script = new();
    private Func<Func<long, Task>, CancellationToken, Task<ApiFailure>> _last = (_, _) => Task.FromResult(ApiFailure.Network);
    private int _connections;

    public int Connections => Volatile.Read(ref _connections);

    /// <summary>Ein Ablauf, der bis zum Trennen offen bleibt, nachdem er <paramref name="upTo"/> gemeldet hat.</summary>
    public static Func<Func<long, Task>, CancellationToken, Task<ApiFailure>> OpenWith(long upTo, TaskCompletionSource? delivered = null) =>
        async (onChanges, cancellationToken) =>
        {
            await onChanges(upTo);
            delivered?.TrySetResult();
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return ApiFailure.None;
        };

    public FakeSyncEvents Then(Func<Func<long, Task>, CancellationToken, Task<ApiFailure>> step)
    {
        _script.Enqueue(step);
        return this;
    }

    public FakeSyncEvents Then(ApiFailure failure) => Then((_, _) => Task.FromResult(failure));

    public Task<ApiFailure> ListenAsync(Uri server, string token, Func<long, Task> onChanges, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _connections);
        if (_script.TryDequeue(out var step))
        {
            _last = step;
        }

        return _last(onChanges, cancellationToken);
    }
}
