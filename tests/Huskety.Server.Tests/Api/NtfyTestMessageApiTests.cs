using System.Net;
using System.Text;
using System.Text.Json;
using Huskety.Contracts;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace Huskety.Server.Tests.Api;

/// <summary>POST /api/v1/account/ntfy/test gegen einen ntfy-Ersatz (WireMock.Net) auf 127.0.0.1, freigegeben per HUSKETY_OUTBOUND_ALLOW.</summary>
[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class NtfyTestMessageApiTests(PostgresFixture postgres) : IDisposable
{
    private const string _token = "tk_geheimes-ntfy-token";

    private static readonly Dictionary<string, string?> _allowLoopback = new() { ["HUSKETY_OUTBOUND_ALLOW"] = "127.0.0.1" };

    private readonly WireMockServer _ntfy = WireMockServer.Start();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private string NtfyUrl => $"http://127.0.0.1:{_ntfy.Port}";

    public void Dispose() => _ntfy.Stop();

    private void Answer(int status) =>
        _ntfy.Given(Request.Create().WithPath("/").UsingPost()).RespondWith(Response.Create().WithStatusCode(status));

    private static Task<HttpResponseMessage> PutAsync(HttpClient client, string json) =>
        client.PutAsync(ApiRoutes.AccountNtfy, new StringContent(json, Encoding.UTF8, "application/json"), Ct);

    [Fact]
    public async Task Test_ErreichbarerServer_SendetNachrichtMitTokenUndLoeschtLetztenFehler()
    {
        Answer(200);
        await using var server = await ApiTestServer.StartAsync(postgres, _allowLoopback);
        await PutAsync(server.Anna, $$"""{"serverUrl":"{{NtfyUrl}}","topic":"anna-erinnerungen","token":"{{_token}}"}""");

        var response = await server.Anna.PostEmptyAsync(ApiRoutes.AccountNtfyTest);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var request = Assert.Single(_ntfy.LogEntries).RequestMessage!;
        Assert.Equal($"Bearer {_token}", request.Headers!["Authorization"].Single());
        using var body = JsonDocument.Parse(request.Body!);
        Assert.Equal("anna-erinnerungen", body.RootElement.GetProperty("topic").GetString());
        Assert.False(string.IsNullOrEmpty(body.RootElement.GetProperty("message").GetString()));
        Assert.Null((await server.Anna.GetApiAsync(ApiRoutes.AccountNtfy).ReadAsync<NtfySettingsResponse>()).LastError);
    }

    [Fact]
    public async Task Test_OhneToken_SendetOhneAuthorization()
    {
        Answer(200);
        await using var server = await ApiTestServer.StartAsync(postgres, _allowLoopback);
        await PutAsync(server.Anna, $$"""{"serverUrl":"{{NtfyUrl}}","topic":"anna"}""");

        var response = await server.Anna.PostEmptyAsync(ApiRoutes.AccountNtfyTest);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.False(Assert.Single(_ntfy.LogEntries).RequestMessage!.Headers!.ContainsKey("Authorization"));
    }

    [Fact]
    public async Task Test_StandardadresseDesServers_WirdOhneEigeneAdresseGenutzt()
    {
        Answer(200);
        var settings = new Dictionary<string, string?>(_allowLoopback) { ["HUSKETY_NTFY_DEFAULT_URL"] = NtfyUrl };
        await using var server = await ApiTestServer.StartAsync(postgres, settings);
        await PutAsync(server.Anna, """{"topic":"anna"}""");

        var response = await server.Anna.PostEmptyAsync(ApiRoutes.AccountNtfyTest);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Single(_ntfy.LogEntries);
    }

    [Theory]
    [InlineData(401, ProblemTypes.NtfyUnauthorized)]
    [InlineData(403, ProblemTypes.NtfyUnauthorized)]
    [InlineData(500, ProblemTypes.NtfyUnreachable)]
    public async Task Test_ServerLehntAb_LiefertProblemTypeUndMerktIhnAlsLetztenFehler(int status, string problemType)
    {
        Answer(status);
        await using var server = await ApiTestServer.StartAsync(postgres, _allowLoopback);
        await PutAsync(server.Anna, $$"""{"serverUrl":"{{NtfyUrl}}","topic":"anna","token":"{{_token}}"}""");

        var response = await server.Anna.PostEmptyAsync(ApiRoutes.AccountNtfyTest);
        var body = await response.Content.ReadAsStringAsync(Ct);

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Contains(problemType, body, StringComparison.Ordinal);
        Assert.DoesNotContain(_token, body, StringComparison.Ordinal);
        Assert.Equal(problemType, (await server.Anna.GetApiAsync(ApiRoutes.AccountNtfy).ReadAsync<NtfySettingsResponse>()).LastError);
    }

    [Fact]
    public async Task Test_NichtErreichbar_LiefertNtfyUnreachable()
    {
        await using var server = await ApiTestServer.StartAsync(postgres, _allowLoopback);
        var closedPort = _ntfy.Port;
        _ntfy.Stop();
        await PutAsync(server.Anna, $$"""{"serverUrl":"http://127.0.0.1:{{closedPort}}","topic":"anna"}""");

        var response = await server.Anna.PostEmptyAsync(ApiRoutes.AccountNtfyTest);

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Equal(ProblemTypes.NtfyUnreachable, await response.ProblemTypeAsync());
    }

    [Theory]
    [InlineData("http://169.254.169.254")]
    [InlineData("http://10.0.0.1:8080")]
    [InlineData("http://[::1]")]
    public async Task Test_GesperrteAdresse_LiefertOutboundBlocked(string address)
    {
        await using var server = await ApiTestServer.StartAsync(postgres, _allowLoopback);
        await PutAsync(server.Anna, $$"""{"serverUrl":"{{address}}","topic":"anna"}""");

        var response = await server.Anna.PostEmptyAsync(ApiRoutes.AccountNtfyTest);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal(ProblemTypes.OutboundBlocked, await response.ProblemTypeAsync());
        Assert.Equal(
            ProblemTypes.OutboundBlocked, (await server.Anna.GetApiAsync(ApiRoutes.AccountNtfy).ReadAsync<NtfySettingsResponse>()).LastError);
    }

    [Fact]
    public async Task Test_OhneAnbindung_LiefertNotFound()
    {
        await using var server = await ApiTestServer.StartAsync(postgres, _allowLoopback);

        var response = await server.Anna.PostEmptyAsync(ApiRoutes.AccountNtfyTest);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(_ntfy.LogEntries);
    }
}
