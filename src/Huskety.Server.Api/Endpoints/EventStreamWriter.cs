using System.Text;
using System.Text.Json;
using Huskety.Contracts;

namespace Huskety.Server.Api.Endpoints;

/// <summary>
/// Schreibt Nummern als Server-Sent Events (<c>event: changes</c>, <c>data: {"upTo":X}</c>). Ohne Ereignis kommt regelmaessig
/// ein Kommentar, damit Proxys die Verbindung nicht als untaetig schliessen.
/// </summary>
internal sealed class EventStreamWriter(HttpResponse response, TimeProvider time, TimeSpan heartbeat)
{
    private const string _ping = ": ping\n\n";

    public async Task WriteAsync(IAsyncEnumerable<long> numbers, CancellationToken cancellationToken)
    {
        await response.StartAsync(cancellationToken);
        using var reading = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var enumerator = numbers.GetAsyncEnumerator(reading.Token);
        var next = enumerator.MoveNextAsync().AsTask();
        try
        {
            while (await NextAsync(next, cancellationToken))
            {
                await WriteRawAsync(Event(enumerator.Current), cancellationToken);
                next = enumerator.MoveNextAsync().AsTask();
            }
        }
        finally
        {
            // Ein laufendes MoveNextAsync muss enden, bevor die Folge entsorgt werden darf.
            await reading.CancelAsync();
            await next.ContinueWith(_ => { }, CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
            await enumerator.DisposeAsync();
        }
    }

    /// <summary>Wartet auf die naechste Nummer und schreibt solange Lebenszeichen; false, wenn die Folge zu Ende ist.</summary>
    private async Task<bool> NextAsync(Task<bool> next, CancellationToken cancellationToken)
    {
        while (true)
        {
            using var pause = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            var beat = Task.Delay(heartbeat, time, pause.Token);
            if (await Task.WhenAny(next, beat) == next)
            {
                await pause.CancelAsync();
                return await next;
            }

            cancellationToken.ThrowIfCancellationRequested();
            await WriteRawAsync(_ping, cancellationToken);
        }
    }

    private static string Event(long number) =>
        $"event: {ChangesEvent.Name}\ndata: {JsonSerializer.Serialize(new ChangesEvent(number), JsonSerializerOptions.Web)}\n\n";

    private async Task WriteRawAsync(string text, CancellationToken cancellationToken)
    {
        await response.Body.WriteAsync(Encoding.UTF8.GetBytes(text), cancellationToken);
        await response.Body.FlushAsync(cancellationToken);
    }
}
