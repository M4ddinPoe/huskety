using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Huskety.App.Application.Abstractions;
using Huskety.Contracts;

namespace Huskety.App.Infrastructure.Sync;

/// <summary>Client fuer die Live-Aktualisierung unter <c>/api/v1/events</c> (Server-Sent Events, US-408).</summary>
internal sealed class HttpSyncEvents(HttpClient http, TimeProvider time) : ISyncEvents
{
    /// <summary>Der Server schickt alle 25 Sekunden ein Lebenszeichen; bleibt so lange alles still, ist die Verbindung weg.</summary>
    private static readonly TimeSpan _idle = TimeSpan.FromSeconds(60);

    public async Task<ApiFailure> ListenAsync(Uri server, string token, Func<long, Task> onChanges, CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(server, ApiRoutes.Events));
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
            using var response = await SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return response.StatusCode == HttpStatusCode.Unauthorized ? ApiFailure.Unauthorized : ApiFailure.Other;
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var reader = new StreamReader(stream);
            await ReadAllAsync(new EventStreamReader(reader, time, _idle), onChanges, cancellationToken);
            return ApiFailure.None;
        }
        catch (Exception exception) when (IsNetworkFailure(exception, cancellationToken))
        {
            return ApiFailure.Network;
        }
    }

    private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using var quiet = new CancellationTokenSource(_idle, time);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, quiet.Token);
        return await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, linked.Token);
    }

    private static async Task ReadAllAsync(EventStreamReader events, Func<long, Task> onChanges, CancellationToken cancellationToken)
    {
        while (await events.ReadAsync(cancellationToken) is { } item)
        {
            if (item.Name == ChangesEvent.Name && UpTo(item.Data) is { } upTo)
            {
                await onChanges(upTo);
            }
        }
    }

    /// <summary>Ein unlesbares Ereignis wird uebergangen; das naechste traegt ohnehin den neuesten Stand.</summary>
    private static long? UpTo(string data)
    {
        try
        {
            return JsonSerializer.Deserialize<ChangesEvent>(data, JsonSerializerOptions.Web)?.UpTo;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Netz- und Zeitfehler zaehlen als Abbruch der Verbindung, ein vom Aufrufer angeforderter Abbruch nicht.</summary>
    private static bool IsNetworkFailure(Exception exception, CancellationToken cancellationToken) =>
        exception is HttpRequestException or IOException
        || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested);
}
