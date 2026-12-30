using System.Net;
using System.Text;
using System.Text.Json;
using Huskety.App.Application.Abstractions;
using Huskety.App.Infrastructure.Account;
using Huskety.Contracts;

namespace Huskety.App.Tests.Ai;

public sealed class HttpAiApiTests
{
    private static readonly Uri _server = new("https://huskety.example.org");
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;
    private readonly List<(HttpMethod Method, string Path, string? Body)> _requests = [];

    [Fact]
    public async Task GetAiAsync_LiestQuelleUndOhneSchluessel()
    {
        var api = Create(HttpStatusCode.OK, """{"baseUrl":null,"model":null,"hasKey":false,"source":"admin"}""");

        var result = await api.GetAiAsync(_server, "token", _ct);

        Assert.True(result.IsSuccess);
        Assert.Equal(AiSources.Admin, result.Value!.Source);
        Assert.Equal((HttpMethod.Get, ApiRoutes.AccountAi), (_requests[0].Method, _requests[0].Path));
    }

    [Fact]
    public async Task PutAiAsync_SendetAnKontoAi()
    {
        var api = Create(HttpStatusCode.OK, """{"baseUrl":"https://ai.example.org/v1","model":"m","hasKey":true,"source":"own"}""");

        var result = await api.PutAiAsync(_server, "token", new AccountAiRequest("https://ai.example.org/v1", "m", "sk"), _ct);

        Assert.True(result.IsSuccess);
        var request = Assert.Single(_requests);
        Assert.Equal((HttpMethod.Put, ApiRoutes.AccountAi), (request.Method, request.Path));
        using var body = JsonDocument.Parse(request.Body!);
        Assert.Equal("sk", body.RootElement.GetProperty("apiKey").GetString());
    }

    [Fact]
    public async Task DeleteAiAsync_SendetDelete()
    {
        var api = Create(HttpStatusCode.NoContent, string.Empty);

        Assert.True((await api.DeleteAiAsync(_server, "token", _ct)).IsSuccess);
        Assert.Equal((HttpMethod.Delete, ApiRoutes.AccountAi), (_requests[0].Method, _requests[0].Path));
    }

    [Fact]
    public async Task TestAiAsync_204_IstErfolgAnTestRoute()
    {
        var api = Create(HttpStatusCode.NoContent, string.Empty);

        Assert.True((await api.TestAiAsync(_server, "token", _ct)).IsSuccess);
        Assert.Equal((HttpMethod.Post, ApiRoutes.AccountAiTest), (_requests[0].Method, _requests[0].Path));
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden, ProblemTypes.OwnAiDisabled, ApiFailure.OwnAiDisabled)]
    [InlineData(HttpStatusCode.BadGateway, ProblemTypes.AiUnauthorized, ApiFailure.AiUnauthorized)]
    [InlineData(HttpStatusCode.BadGateway, ProblemTypes.AiUnreachable, ApiFailure.AiUnreachable)]
    [InlineData(HttpStatusCode.UnprocessableEntity, ProblemTypes.OutboundBlocked, ApiFailure.OutboundBlocked)]
    [InlineData(HttpStatusCode.NotFound, ProblemTypes.NotFound, ApiFailure.NotFound)]
    public async Task TestAiAsync_ProblemType_WirdUebersetzt(HttpStatusCode status, string type, ApiFailure expected)
    {
        var api = Create(status, $$"""{"type":"{{type}}"}""");

        var result = await api.TestAiAsync(_server, "token", _ct);

        Assert.Equal(expected, result.Failure);
    }

    private HttpAccountApi Create(HttpStatusCode status, string json) =>
        new(new HttpClient(new StubHandler(_requests, status, json)));

    private sealed class StubHandler(
        List<(HttpMethod Method, string Path, string? Body)> requests, HttpStatusCode status, string json) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            requests.Add((request.Method, request.RequestUri!.AbsolutePath, body));
            return new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        }
    }
}
