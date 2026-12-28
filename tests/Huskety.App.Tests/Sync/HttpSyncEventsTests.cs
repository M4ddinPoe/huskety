using System.Net;
using System.Text;
using Huskety.App.Application.Abstractions;
using Huskety.App.Infrastructure.Sync;
using Huskety.Contracts;

namespace Huskety.App.Tests.Sync;

/// <summary>Der Client der Live-Aktualisierung liest nur die Nummern aus <c>changes</c>, nie Inhalte (US-408).</summary>
public sealed class HttpSyncEventsTests
{
    private static readonly Uri _server = new("https://huskety.example.org");
    private static readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    private sealed class StubHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "text/event-stream") });
        }
    }

    private static async Task<(ApiFailure Failure, List<long> UpTo, StubHandler Handler)> ListenAsync(HttpStatusCode status, string body)
    {
        var handler = new StubHandler(status, body);
        using var http = new HttpClient(handler);
        var received = new List<long>();
        var failure = await new HttpSyncEvents(http, TimeProvider.System).ListenAsync(
            _server,
            "geheim",
            upTo =>
            {
                received.Add(upTo);
                return Task.CompletedTask;
            },
            _ct);
        return (failure, received, handler);
    }

    [Fact]
    public async Task ListenAsync_StromMitEreignissen_MeldetDieNummernUndUebergehtLebenszeichen()
    {
        const string body = "event: changes\ndata: {\"upTo\":3}\n\n: ping\n\nevent: other\ndata: {\"upTo\":99}\n\n"
            + "event:changes\r\ndata: {\"upTo\":5}\r\n\r\n";

        var (failure, upTo, handler) = await ListenAsync(HttpStatusCode.OK, body);

        Assert.Equal(ApiFailure.None, failure);
        Assert.Equal([3L, 5L], upTo);
        Assert.Equal(new Uri(_server, ApiRoutes.Events), handler.Request!.RequestUri);
        Assert.Equal("Bearer", handler.Request.Headers.Authorization!.Scheme);
        Assert.Equal("geheim", handler.Request.Headers.Authorization.Parameter);
    }

    [Fact]
    public async Task ListenAsync_UnlesbaresEreignis_WirdUebergangen()
    {
        var (failure, upTo, _) = await ListenAsync(HttpStatusCode.OK, "event: changes\ndata: kaputt\n\nevent: changes\ndata: {\"upTo\":4}\n\n");

        Assert.Equal(ApiFailure.None, failure);
        Assert.Equal([4L], upTo);
    }

    [Fact]
    public async Task ListenAsync_TokenAbgelehnt_MeldetUnauthorized()
    {
        var (failure, upTo, _) = await ListenAsync(HttpStatusCode.Unauthorized, string.Empty);

        Assert.Equal(ApiFailure.Unauthorized, failure);
        Assert.Empty(upTo);
    }

    [Fact]
    public async Task ListenAsync_ServerFehler_MeldetOther()
    {
        var (failure, _, _) = await ListenAsync(HttpStatusCode.BadGateway, string.Empty);

        Assert.Equal(ApiFailure.Other, failure);
    }

    [Fact]
    public async Task ListenAsync_KeineVerbindung_MeldetNetzfehler()
    {
        using var http = new HttpClient(new FailingHandler());

        var failure = await new HttpSyncEvents(http, TimeProvider.System).ListenAsync(_server, "geheim", _ => Task.CompletedTask, _ct);

        Assert.Equal(ApiFailure.Network, failure);
    }

    private sealed class FailingHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new HttpRequestException("Verbindung abgelehnt");
    }
}
