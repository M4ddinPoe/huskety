using System.Net;
using System.Text;
using System.Text.Json;
using Huskety.App.Application.Abstractions;
using Huskety.App.Infrastructure.Account;
using Huskety.Contracts;

namespace Huskety.App.Tests.Ntfy;

public sealed class HttpNtfyApiTests
{
    private static readonly Uri _server = new("https://huskety.example.org");
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;
    private readonly List<(HttpMethod Method, string Path, string? Body)> _requests = [];

    [Fact]
    public async Task PutNtfyAsync_SendetAnKontoNtfyUndLiestAntwort()
    {
        var api = Create(HttpStatusCode.OK, """{"serverUrl":null,"effectiveServerUrl":"https://ntfy.sh","topic":"huskety","hasToken":true,"hideTitle":true,"lastError":null}""");

        var result = await api.PutNtfyAsync(_server, "token", new NtfySettingsRequest(null, "huskety", "tk", true), _ct);

        Assert.True(result.IsSuccess);
        Assert.Equal("https://ntfy.sh", result.Value!.EffectiveServerUrl);
        var request = Assert.Single(_requests);
        Assert.Equal(HttpMethod.Put, request.Method);
        Assert.Equal(ApiRoutes.AccountNtfy, request.Path);
        using var body = JsonDocument.Parse(request.Body!);
        Assert.Equal("tk", body.RootElement.GetProperty("token").GetString());
    }

    [Fact]
    public async Task TestNtfyAsync_204_IstErfolgAnTestRoute()
    {
        var api = Create(HttpStatusCode.NoContent, string.Empty);

        var result = await api.TestNtfyAsync(_server, "token", _ct);

        Assert.True(result.IsSuccess);
        Assert.Equal((HttpMethod.Post, ApiRoutes.AccountNtfyTest), (_requests[0].Method, _requests[0].Path));
    }

    [Fact]
    public async Task GetNtfyAsync_404_IstNotFound()
    {
        var api = Create(HttpStatusCode.NotFound, $$"""{"type":"{{ProblemTypes.NotFound}}"}""");

        var result = await api.GetNtfyAsync(_server, "token", _ct);

        Assert.Equal(ApiFailure.NotFound, result.Failure);
    }

    [Fact]
    public async Task DeleteNtfyAsync_SendetDelete()
    {
        var api = Create(HttpStatusCode.NoContent, string.Empty);

        Assert.True((await api.DeleteNtfyAsync(_server, "token", _ct)).IsSuccess);
        Assert.Equal(HttpMethod.Delete, _requests[0].Method);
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
