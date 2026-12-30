using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Huskety.App.Application.Abstractions;
using Huskety.App.Infrastructure.Account;
using Huskety.Contracts;

namespace Huskety.App.Tests.Scan;

public sealed class HttpScanApiTests
{
    private static readonly Uri _server = new("https://huskety.example.org");
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;
    private readonly List<CapturedRequest> _requests = [];

    [Fact]
    public async Task ScanAsync_SendetBildAlsMultipartImFeldImage()
    {
        var api = Create(HttpStatusCode.OK, """{"items":[{"title":"Milch","dueDate":"2026-12-31"}]}""");

        var result = await api.ScanAsync(_server, "token", [0xFF, 0xD8, 0x01], _ct);

        Assert.True(result.IsSuccess);
        Assert.Equal(new ScanItem("Milch", "2026-12-31"), Assert.Single(result.Value!.Items));
        var request = Assert.Single(_requests);
        Assert.Equal((HttpMethod.Post, ApiRoutes.Scan), (request.Method, request.Path));
        Assert.Equal("Bearer token", request.Authorization);
        Assert.Equal("multipart/form-data", request.MediaType);
        Assert.Equal(HttpAccountApi.ScanImageField, request.PartName);
        Assert.Equal("image/jpeg", request.PartMediaType);
        Assert.Equal([0xFF, 0xD8, 0x01], request.PartBytes);
    }

    [Theory]
    [InlineData(HttpStatusCode.RequestEntityTooLarge, ProblemTypes.ImageTooLarge, ApiFailure.ImageTooLarge)]
    [InlineData(HttpStatusCode.UnsupportedMediaType, ProblemTypes.UnsupportedImage, ApiFailure.UnsupportedImage)]
    [InlineData(HttpStatusCode.BadRequest, ProblemTypes.Validation, ApiFailure.Validation)]
    [InlineData(HttpStatusCode.Conflict, ProblemTypes.AiNotConfigured, ApiFailure.AiNotConfigured)]
    [InlineData(HttpStatusCode.TooManyRequests, ProblemTypes.ScanLimit, ApiFailure.ScanLimit)]
    [InlineData(HttpStatusCode.UnprocessableEntity, ProblemTypes.OutboundBlocked, ApiFailure.OutboundBlocked)]
    [InlineData(HttpStatusCode.BadGateway, ProblemTypes.AiUnauthorized, ApiFailure.AiUnauthorized)]
    [InlineData(HttpStatusCode.BadGateway, ProblemTypes.AiUnreachable, ApiFailure.AiUnreachable)]
    [InlineData(HttpStatusCode.Unauthorized, null, ApiFailure.Unauthorized)]
    public async Task ScanAsync_ProblemType_WirdUebersetzt(HttpStatusCode status, string? type, ApiFailure expected)
    {
        var api = Create(status, type is null ? "{}" : $$"""{"type":"{{type}}"}""");

        var result = await api.ScanAsync(_server, "token", [0xFF], _ct);

        Assert.Equal(expected, result.Failure);
    }

    [Fact]
    public async Task ScanAsync_ScanGrenze_LiefertWartezeit()
    {
        var api = Create(HttpStatusCode.TooManyRequests, $$"""{"type":"{{ProblemTypes.ScanLimit}}"}""", retryAfterSeconds: 120);

        var result = await api.ScanAsync(_server, "token", [0xFF], _ct);

        Assert.Equal(TimeSpan.FromSeconds(120), result.RetryAfter);
    }

    [Fact]
    public async Task ScanAsync_AbbruchDurchAufrufer_WirdWeitergereicht()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        var api = Create(HttpStatusCode.OK, "{}");

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => api.ScanAsync(_server, "token", [0xFF], cancellation.Token));
    }

    private HttpAccountApi Create(HttpStatusCode status, string json, int? retryAfterSeconds = null) =>
        new(new HttpClient(new StubHandler(_requests, status, json, retryAfterSeconds)));

    private sealed record CapturedRequest(
        HttpMethod Method, string Path, string? Authorization, string? MediaType, string? PartName, string? PartMediaType, byte[]? PartBytes);

    private sealed class StubHandler(
        List<CapturedRequest> requests, HttpStatusCode status, string json, int? retryAfterSeconds) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var form = request.Content as MultipartFormDataContent;
            var part = form?.FirstOrDefault();
            requests.Add(new CapturedRequest(
                request.Method,
                request.RequestUri!.AbsolutePath,
                request.Headers.Authorization?.ToString(),
                request.Content?.Headers.ContentType?.MediaType,
                part?.Headers.ContentDisposition?.Name?.Trim('"'),
                part?.Headers.ContentType?.MediaType,
                part is null ? null : await part.ReadAsByteArrayAsync(cancellationToken)));
            var response = new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
            if (retryAfterSeconds is { } seconds)
            {
                response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(seconds));
            }

            return response;
        }
    }
}
