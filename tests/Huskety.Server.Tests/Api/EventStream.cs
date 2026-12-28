using System.Text.Json;
using Huskety.Contracts;
using Huskety.Server.Infrastructure.Notifications;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.Server.Tests.Api;

/// <summary>Liest den Strom unter /api/v1/events wie die App: nur die Nummern aus den Ereignissen <c>changes</c>.</summary>
internal sealed class EventStream : IAsyncDisposable
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(20);

    private readonly HttpResponseMessage _response;
    private readonly StreamReader _reader;

    private EventStream(HttpResponseMessage response, StreamReader reader)
    {
        _response = response;
        _reader = reader;
    }

    public string? MediaType => _response.Content.Headers.ContentType?.MediaType;

    /// <summary>Wartet, bis der Server die Meldungen der Datenbank empfaengt; vorher geoeffnete Stroeme wuerden neu beginnen.</summary>
    public static async Task WaitUntilListeningAsync(ApiTestServer server)
    {
        var feed = server.Services.GetRequiredService<ChangeFeed>();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(_timeout);
        while (!feed.IsListening)
        {
            await Task.Delay(20, timeout.Token);
        }
    }

    public static async Task<EventStream> OpenAsync(HttpClient client)
    {
        var ct = TestContext.Current.CancellationToken;
        using var request = new HttpRequestMessage(HttpMethod.Get, ApiRoutes.Events);
        var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        return new EventStream(response, new StreamReader(await response.Content.ReadAsStreamAsync(ct)));
    }

    /// <summary>Die naechste gemeldete Nummer; <c>null</c>, wenn der Strom endet. Kommt nichts, scheitert der Test nach einer Frist.</summary>
    public async Task<long?> NextAsync()
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(_timeout);
        string? name = null;
        try
        {
            while (await _reader.ReadLineAsync(timeout.Token) is { } line)
            {
                if (line.StartsWith("event: ", StringComparison.Ordinal))
                {
                    name = line["event: ".Length..];
                }
                else if (line.StartsWith("data: ", StringComparison.Ordinal) && name == ChangesEvent.Name)
                {
                    return JsonSerializer.Deserialize<ChangesEvent>(line["data: ".Length..], JsonSerializerOptions.Web)!.UpTo;
                }
            }
        }
        catch (Exception exception) when (exception is IOException or HttpRequestException or ObjectDisposedException)
        {
            // Der Server wurde beendet: Der Strom ist zu Ende.
        }

        return null;
    }

    public ValueTask DisposeAsync()
    {
        _reader.Dispose();
        _response.Dispose();
        return ValueTask.CompletedTask;
    }
}
