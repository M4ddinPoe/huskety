using System.Net;
using Huskety.Contracts;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace Huskety.Server.Tests.Ai;

/// <summary>Seite /admin/ki gegen echtes PostgreSQL und einen KI-Ersatz (WireMock.Net auf 127.0.0.1, per HUSKETY_OUTBOUND_ALLOW frei).</summary>
[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class AdminAiPageTests(PostgresFixture postgres) : IDisposable
{
    private const string _page = AdminAiSession.Page;
    private const string _key = "sk-test-nur-fuer-tests-4711";
    private const string _model = "mistral-small-latest";

    private readonly WireMockServer _ai = WireMockServer.Start();
    private readonly CapturingLoggerProvider _logs = new();

    private string AiUrl => $"http://127.0.0.1:{_ai.Port}/v1";

    public void Dispose()
    {
        _ai.Stop();
        _logs.Dispose();
    }

    private void Answer(int status, TimeSpan? delay = null)
    {
        var response = Response.Create().WithStatusCode(status).WithBody("""{"data":[{"id":"geheime-antwort"}]}""");
        _ai.Given(Request.Create().WithPath("/v1/models").UsingGet())
            .RespondWith(delay is { } wait ? response.WithDelay(wait) : response);
    }

    private async Task<AdminAiSession> StartAsync(TimeSpan? outboundTimeout = null) =>
        await AdminAiSession.StartAsync(await postgres.CreateDatabaseAsync(), _logs, outboundTimeout);

    [Fact]
    public async Task Seite_OhneAnmeldung_LeitetAufLoginUm()
    {
        await using var session = await StartAsync();
        using var anonymous = new AdminWebClient(session.Factory);

        using var response = await anonymous.GetAsync(_page);

        Assert.True(AdminWebClient.IsRedirectTo(response, "/admin/login"));
    }

    [Fact]
    public async Task Seite_OhneAnbieter_ZeigtVorgabeUndEigeneZugaengeErlaubt()
    {
        await using var session = await StartAsync();

        var html = await session.Admin.GetHtmlAsync(_page);

        Assert.Contains("value=\"https://api.mistral.ai/v1\"", html, StringComparison.Ordinal);
        Assert.Contains("name=\"AllowOwnProviders\" value=\"true\" checked=\"checked\"", html, StringComparison.Ordinal);
        Assert.Contains(_model, html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Speichern_MitSchluessel_SchluesselNieImHtmlUndNurVerschluesselt()
    {
        await using var session = await StartAsync();

        var saved = await session.SaveAsync(AiUrl, _model, _key);
        var shown = await session.Admin.GetHtmlAsync(_page);

        Assert.Contains("class=\"noticeBanner\"", saved, StringComparison.Ordinal);
        Assert.DoesNotContain(_key, saved, StringComparison.Ordinal);
        Assert.DoesNotContain(_key, shown, StringComparison.Ordinal);
        var stored = await session.StoredProtectedKeyAsync();
        Assert.NotNull(stored);
        Assert.DoesNotContain(_key, stored, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SchluesselLoeschen_GespeicherterSchluessel_IstDanachWeg()
    {
        await using var session = await StartAsync();
        await session.SaveAsync(AiUrl, _model, _key);

        using var response = await session.Admin.PostAsync(_page, _page + "?handler=RemoveKey");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(await session.AnyStoredAsync());
        Assert.Null(await session.StoredProtectedKeyAsync());
    }

    [Fact]
    public async Task Speichern_OhneModell_ZeigtFehlerUndSpeichertNichts()
    {
        await using var session = await StartAsync();

        var html = await session.SaveAsync(AiUrl, "", _key);

        Assert.Contains("class=\"noticeBanner error\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain(_key, html, StringComparison.Ordinal);
        Assert.False(await session.AnyStoredAsync());
    }

    [Fact]
    public async Task VerbindungTesten_Erfolg_RuftModelsMitSchluesselAufUndLoggtNichtsGeheimes()
    {
        Answer(200);
        await using var session = await StartAsync();
        await session.SaveAsync(AiUrl, _model, _key);

        var html = await session.TestConnectionAsync();

        Assert.Contains("class=\"noticeBanner\"", html, StringComparison.Ordinal);
        var request = Assert.Single(_ai.LogEntries).RequestMessage!;
        Assert.Equal("/v1/models", request.Path);
        Assert.Equal($"Bearer {_key}", request.Headers!["Authorization"].Single());
        Assert.Contains(_logs.Messages, message => message.Contains("Status 200", StringComparison.Ordinal));
        Assert.DoesNotContain(_logs.Messages, message => message.Contains(_key, StringComparison.Ordinal));
        Assert.DoesNotContain(_logs.Messages, message => message.Contains("geheime-antwort", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(401, ProblemTypes.AiUnauthorized)]
    [InlineData(403, ProblemTypes.AiUnauthorized)]
    [InlineData(500, ProblemTypes.AiUnreachable)]
    public async Task VerbindungTesten_AnbieterLehntAb_ZeigtFehler(int status, string problemType)
    {
        Answer(status);
        await using var session = await StartAsync();
        await session.SaveAsync(AiUrl, _model, _key);

        var html = await session.TestConnectionAsync();

        Assert.Contains($"class=\"noticeBanner error\" role=\"alert\" data-problem=\"{problemType}\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain(_key, html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task VerbindungTesten_Zeitueberschreitung_ZeigtNichtErreichbar()
    {
        Answer(200, delay: TimeSpan.FromSeconds(10));
        await using var session = await StartAsync(outboundTimeout: TimeSpan.FromSeconds(1));
        await session.SaveAsync(AiUrl, _model, _key);

        var html = await session.TestConnectionAsync();

        Assert.Contains($"data-problem=\"{ProblemTypes.AiUnreachable}\"", html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("http://169.254.169.254/v1")]
    [InlineData("http://10.0.0.1:8080/v1")]
    public async Task VerbindungTesten_GesperrteAdresse_ZeigtOutboundBlocked(string baseUrl)
    {
        await using var session = await StartAsync();
        await session.SaveAsync(baseUrl, _model, _key);

        var html = await session.TestConnectionAsync();

        Assert.Contains($"data-problem=\"{ProblemTypes.OutboundBlocked}\"", html, StringComparison.Ordinal);
        Assert.Empty(_ai.LogEntries);
    }
}
