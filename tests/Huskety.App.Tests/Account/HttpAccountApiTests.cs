using System.Net;
using System.Text;
using Huskety.App.Application.Abstractions;
using Huskety.App.Infrastructure.Account;
using Huskety.Contracts;

namespace Huskety.App.Tests.Account;

public sealed class HttpAccountApiTests
{
    private static readonly Uri _server = new("https://huskety.example.org");
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, ProblemTypes.InvalidCredentials, ApiFailure.InvalidCredentials)]
    [InlineData(HttpStatusCode.Unauthorized, null, ApiFailure.Unauthorized)]
    [InlineData(HttpStatusCode.Unauthorized, "https://huskety.app/problems/anderes", ApiFailure.Unauthorized)]
    [InlineData(HttpStatusCode.Locked, ProblemTypes.LoginLocked, ApiFailure.Locked)]
    [InlineData(HttpStatusCode.TooManyRequests, null, ApiFailure.Locked)]
    [InlineData(HttpStatusCode.NotFound, null, ApiFailure.NotFound)]
    [InlineData(HttpStatusCode.BadRequest, null, ApiFailure.Validation)]
    [InlineData(HttpStatusCode.InternalServerError, null, ApiFailure.Other)]
    [InlineData(HttpStatusCode.UnprocessableEntity, ProblemTypes.OutboundBlocked, ApiFailure.OutboundBlocked)]
    [InlineData(HttpStatusCode.BadGateway, ProblemTypes.NtfyUnauthorized, ApiFailure.NtfyUnauthorized)]
    [InlineData(HttpStatusCode.BadGateway, ProblemTypes.NtfyUnreachable, ApiFailure.NtfyUnreachable)]
    [InlineData(HttpStatusCode.BadGateway, null, ApiFailure.Other)]
    public async Task LogoutAsync_Fehlerantwort_WirdAufApiFailureAbgebildet(HttpStatusCode status, string? type, ApiFailure expected)
    {
        var api = Create(_ => Respond(status, type is null ? "{}" : $"{{\"type\":\"{type}\"}}"));

        var result = await api.LogoutAsync(_server, "token", _ct);

        Assert.Equal(expected, result.Failure);
        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task LoginAsync_FalschesPasswortMit401_IstInvalidCredentialsNichtUnauthorized()
    {
        var api = Create(_ => Respond(HttpStatusCode.Unauthorized, $"{{\"type\":\"{ProblemTypes.InvalidCredentials}\"}}"));

        var result = await api.LoginAsync(_server, new LoginRequest("anna", "falsch", "Laptop"), _ct);

        Assert.Equal(ApiFailure.InvalidCredentials, result.Failure);
    }

    [Theory]
    [InlineData("{\"type\":42}")]
    [InlineData("{\"type\":null}")]
    [InlineData("[1,2]")]
    public async Task LogoutAsync_UnerwarteteFormImFehlerkoerper_FaelltAufStatusZurueck(string body)
    {
        var api = Create(_ => Respond(HttpStatusCode.Unauthorized, body));

        var result = await api.LogoutAsync(_server, "token", _ct);

        Assert.Equal(ApiFailure.Unauthorized, result.Failure);
    }

    [Fact]
    public async Task LogoutAsync_KeinJsonImFehlerkoerper_FaelltAufStatusZurueck()
    {
        var api = Create(_ => Respond(HttpStatusCode.Unauthorized, "<html>nope</html>"));

        var result = await api.LogoutAsync(_server, "token", _ct);

        Assert.Equal(ApiFailure.Unauthorized, result.Failure);
    }

    [Fact]
    public async Task LogoutAsync_RetryAfter_WirdUebernommen()
    {
        var api = Create(_ =>
        {
            var response = Respond(HttpStatusCode.TooManyRequests, "{}");
            response.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromSeconds(30));
            return response;
        });

        var result = await api.LogoutAsync(_server, "token", _ct);

        Assert.Equal(TimeSpan.FromSeconds(30), result.RetryAfter);
    }

    [Fact]
    public async Task LogoutAsync_VerbindungsfehlerOderZeitlimit_IstNetzwerkfehler()
    {
        var failing = Create(_ => throw new HttpRequestException("weg"));
        var timeout = Create(_ => throw new TaskCanceledException("Zeitlimit"));

        Assert.Equal(ApiFailure.Network, (await failing.LogoutAsync(_server, "token", _ct)).Failure);
        Assert.Equal(ApiFailure.Network, (await timeout.LogoutAsync(_server, "token", _ct)).Failure);
    }

    [Fact]
    public async Task LogoutAsync_AbbruchDurchAufrufer_WirdWeitergereicht()
    {
        using var cancellation = new CancellationTokenSource();
        var api = Create(request =>
        {
            cancellation.Cancel();
            throw new TaskCanceledException("abgebrochen", null, cancellation.Token);
        });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => api.LogoutAsync(_server, "token", cancellation.Token));
    }

    [Fact]
    public async Task ListSessionsAsync_403MitPasswortwechsel_IstEigenerFehler()
    {
        var api = Create(_ => Respond(HttpStatusCode.Forbidden, $"{{\"type\":\"{ProblemTypes.PasswordChangeRequired}\"}}"));

        var result = await api.ListSessionsAsync(_server, "token", _ct);

        Assert.Equal(ApiFailure.PasswordChangeRequired, result.Failure);
    }

    [Fact]
    public async Task GetInfoAsync_204OhneKoerper_IstFehlerStattNull()
    {
        var api = Create(_ => new HttpResponseMessage(HttpStatusCode.NoContent));

        var result = await api.GetInfoAsync(_server, _ct);

        Assert.Equal(ApiFailure.Other, result.Failure);
        Assert.Null(result.Value);
    }

    [Fact]
    public async Task LogoutAsync_204_IstErfolg()
    {
        var api = Create(_ => new HttpResponseMessage(HttpStatusCode.NoContent));

        Assert.True((await api.LogoutAsync(_server, "token", _ct)).IsSuccess);
    }

    [Fact]
    public async Task GetInfoAsync_UngueltigesJson_IstServerfehlerNichtNetzwerk()
    {
        var api = Create(_ => Respond(HttpStatusCode.OK, "{ kaputt"));

        var result = await api.GetInfoAsync(_server, _ct);

        Assert.Equal(ApiFailure.Other, result.Failure);
    }

    [Fact]
    public async Task SendAsync_HttpAnOeffentlicheAdresse_VerbindetNichtUndMeldetNetzwerkfehler()
    {
        using var client = new HttpClient(new SocketsHttpHandler { ConnectCallback = PrivateAddressConnector.ConnectAsync });
        var api = new HttpAccountApi(client);

        var result = await api.LogoutAsync(new Uri("http://93.184.216.34"), "token", _ct);

        Assert.Equal(ApiFailure.Network, result.Failure);
    }

    private static HttpResponseMessage Respond(HttpStatusCode status, string json) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/problem+json") };

    private static HttpAccountApi Create(Func<HttpRequestMessage, HttpResponseMessage> respond) =>
        new(new HttpClient(new StubHandler(respond)));

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(respond(request));
    }
}
