using System.Net;
using System.Text;
using Huskety.App.Application.Abstractions;
using Huskety.App.Infrastructure.Account;
using Huskety.Contracts;

namespace Huskety.App.Tests.Import;

/// <summary>US-702b: Der Client sendet die Datei unveraendert und uebersetzt jeden Problem-Type des Imports (US-702a).</summary>
public sealed class HttpImportApiTests
{
    private static readonly Uri _server = new("https://huskety.example.org");
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;
    private readonly List<Sent> _requests = [];

    [Fact]
    public async Task ImportAsync_Erfolg_SendetDateiAlsJsonMitTokenUndLiestZahlen()
    {
        var api = Create(HttpStatusCode.OK, """
            {"folders":{"imported":1,"skipped":0},"lists":{"imported":2,"skipped":1},"tasks":{"imported":5,"skipped":3}}
            """);
        var file = Encoding.UTF8.GetBytes("""{"format":"huskety-export"}""");

        var result = await api.ImportAsync(_server, "token", file, _ct);

        Assert.True(result.IsSuccess);
        Assert.Equal((1, 2, 5, 3), (result.Value!.Folders.Imported, result.Value.Lists.Imported, result.Value.Tasks.Imported, result.Value.Tasks.Skipped));
        var sent = Assert.Single(_requests);
        Assert.Equal((HttpMethod.Post, ApiRoutes.Import, "Bearer token", "application/json"), (sent.Method, sent.Path, sent.Authorization, sent.ContentType));
        Assert.Equal(file, sent.Body);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, ProblemTypes.ImportInvalid, ApiFailure.ImportInvalid)]
    [InlineData(HttpStatusCode.UnsupportedMediaType, ProblemTypes.ImportInvalid, ApiFailure.ImportInvalid)]
    [InlineData(HttpStatusCode.UnprocessableEntity, ProblemTypes.ImportVersion, ApiFailure.ImportVersion)]
    [InlineData(HttpStatusCode.RequestEntityTooLarge, ProblemTypes.ImportTooLarge, ApiFailure.ImportTooLarge)]
    [InlineData(HttpStatusCode.RequestEntityTooLarge, null, ApiFailure.ImportTooLarge)]
    [InlineData(HttpStatusCode.Unauthorized, null, ApiFailure.Unauthorized)]
    [InlineData(HttpStatusCode.InternalServerError, null, ApiFailure.Other)]
    public async Task ImportAsync_Fehler_WirdUebersetzt(HttpStatusCode status, string? type, ApiFailure expected)
    {
        var api = Create(status, type is null ? "{}" : $$"""{"type":"{{type}}"}""");

        var result = await api.ImportAsync(_server, "token", "{}"u8.ToArray(), _ct);

        Assert.Equal(expected, result.Failure);
    }

    [Fact]
    public async Task GetInfoAsync_ZuGrossOhneProblemType_IstKeinImportFehler()
    {
        var api = Create(HttpStatusCode.RequestEntityTooLarge, "{}");

        var result = await api.GetInfoAsync(_server, _ct);

        Assert.Equal(ApiFailure.Other, result.Failure);
    }

    [Fact]
    public async Task ImportAsync_KeineVerbindung_IstNetzfehler()
    {
        var api = new HttpAccountApi(new HttpClient(new FailingHandler()));

        var result = await api.ImportAsync(_server, "token", "{}"u8.ToArray(), _ct);

        Assert.Equal(ApiFailure.Network, result.Failure);
    }

    [Fact]
    public async Task ImportAsync_Zeitlimit_IstTimeoutKeinNetzfehler()
    {
        var api = new HttpAccountApi(new HttpClient(new TimeoutHandler()));

        var result = await api.ImportAsync(_server, "token", "{}"u8.ToArray(), _ct);

        Assert.Equal(ApiFailure.Timeout, result.Failure);
    }

    [Fact]
    public async Task ImportAsync_PasswortwechselOffen_IstPasswordChangeRequired()
    {
        var api = Create(HttpStatusCode.Forbidden, $$"""{"type":"{{ProblemTypes.PasswordChangeRequired}}"}""");

        var result = await api.ImportAsync(_server, "token", "{}"u8.ToArray(), _ct);

        Assert.Equal(ApiFailure.PasswordChangeRequired, result.Failure);
    }

    [Fact]
    public async Task GetInfoAsync_Zeitlimit_BleibtNetzfehler()
    {
        var api = new HttpAccountApi(new HttpClient(new TimeoutHandler()));

        var result = await api.GetInfoAsync(_server, _ct);

        Assert.Equal(ApiFailure.Network, result.Failure);
    }

    private HttpAccountApi Create(HttpStatusCode status, string json) => new(new HttpClient(new StubHandler(_requests, status, json)));

    private sealed record Sent(HttpMethod Method, string Path, string? Authorization, string? ContentType, byte[] Body);

    private sealed class StubHandler(List<Sent> requests, HttpStatusCode status, string json) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? [] : await request.Content.ReadAsByteArrayAsync(cancellationToken);
            requests.Add(new Sent(
                request.Method,
                request.RequestUri!.AbsolutePath,
                request.Headers.Authorization?.ToString(),
                request.Content?.Headers.ContentType?.MediaType,
                body));
            return new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/problem+json") };
        }
    }

    private sealed class TimeoutHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new TaskCanceledException("timeout");
    }

    private sealed class FailingHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new HttpRequestException("unreachable");
    }
}
