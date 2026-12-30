using System.Net;
using System.Text.Json;
using Huskety.Contracts;
using Huskety.Server.Tests.Scan;
using WireMock.Server;
using static Huskety.Server.Tests.Api.AccountAiKit;

namespace Huskety.Server.Tests.Api;

/// <summary>POST /api/v1/scan gegen einen KI-Ersatz (WireMock.Net) auf 127.0.0.1, freigegeben per HUSKETY_OUTBOUND_ALLOW.</summary>
[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class ScanApiTests(PostgresFixture postgres) : IDisposable
{
    private readonly WireMockServer _ai = WireMockServer.Start();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _ai.Stop();

    private async Task<ApiTestServer> StartWithOwnAiAsync()
    {
        var server = await ApiTestServer.StartAsync(postgres, ScanKit.AllowLoopback);
        await server.Anna.PutAiAsync(OwnJson(_ai.BaseUrl()));
        return server;
    }

    [Fact]
    public async Task Scan_GueltigeAntwort_LiefertVorschlaegeUndSendetDasBildAlsDataUrl()
    {
        _ai.AnswerChat("""{"items":[{"title":"Milch kaufen","dueDate":"2027-01-15"},{"title":"Arzt anrufen"}]}""");
        await using var server = await StartWithOwnAiAsync();
        var image = TestImages.Png();

        var scan = await server.Anna.ScanAsync(image).ReadAsync<ScanResponse>();

        Assert.Equal([new ScanItem("Milch kaufen", "2027-01-15"), new ScanItem("Arzt anrufen", null)], scan.Items);
        var request = Assert.Single(_ai.LogEntries).RequestMessage!;
        Assert.Equal(ScanKit.ChatPath, request.Path);
        Assert.Equal($"Bearer {Key}", request.Headers!["Authorization"].Single());
        using var body = JsonDocument.Parse(request.Body!);
        Assert.Equal("eigenes-modell", body.RootElement.GetProperty("model").GetString());
        Assert.False(body.RootElement.TryGetProperty("response_format", out _));
        var parts = body.RootElement.GetProperty("messages")[0].GetProperty("content");
        Assert.Equal("text", parts[0].GetProperty("type").GetString());
        Assert.Equal(
            $"data:image/png;base64,{Convert.ToBase64String(image)}",
            parts[1].GetProperty("image_url").GetProperty("url").GetString());
    }

    [Fact]
    public async Task Scan_KaputteAntwort_MachtJedeNichtLeereZeileZumTitel()
    {
        _ai.AnswerChat("Hier sind die Aufgaben:\n\n- Milch kaufen\n");
        await using var server = await StartWithOwnAiAsync();

        var scan = await server.Anna.ScanAsync(TestImages.Jpeg(), mediaType: "image/jpeg").ReadAsync<ScanResponse>();

        Assert.Equal([new ScanItem("Hier sind die Aufgaben:", null), new ScanItem("- Milch kaufen", null)], scan.Items);
    }

    [Fact]
    public async Task Scan_LeereAntwort_LiefertKeineVorschlaege()
    {
        _ai.AnswerChat(string.Empty);
        await using var server = await StartWithOwnAiAsync();

        var scan = await server.Anna.ScanAsync(TestImages.Png()).ReadAsync<ScanResponse>();

        Assert.Empty(scan.Items);
    }

    [Fact]
    public async Task Scan_SpeichertKeineAufgaben()
    {
        _ai.AnswerChat("""{"items":[{"title":"Milch kaufen"}]}""");
        await using var server = await StartWithOwnAiAsync();

        await server.Anna.ScanAsync(TestImages.Png()).ReadAsync<ScanResponse>();
        var tasks = await server.Anna.GetApiAsync(ApiRoutes.Tasks).ReadAsync<Page<TaskResponse>>();

        Assert.Empty(tasks.Items);
    }

    [Theory]
    [InlineData("kein json", 200, ProblemTypes.AiUnreachable)]
    [InlineData("""{"choices":[]}""", 200, ProblemTypes.AiUnreachable)]
    [InlineData("{}", 500, ProblemTypes.AiUnreachable)]
    [InlineData("{}", 401, ProblemTypes.AiUnauthorized)]
    public async Task Scan_AnbieterAntwortetMitFehler_LiefertProblemTypeOhneSchluessel(string body, int status, string problemType)
    {
        _ai.AnswerChatRaw(body, status);
        await using var server = await StartWithOwnAiAsync();

        var response = await server.Anna.ScanAsync(TestImages.Png());

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Equal(problemType, await response.ProblemTypeAsync());
        Assert.DoesNotContain(Key, await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Scan_GesperrteAdresse_LiefertOutboundBlocked()
    {
        await using var server = await ApiTestServer.StartAsync(postgres, ScanKit.AllowLoopback);
        await server.Anna.PutAiAsync(OwnJson("http://169.254.169.254/v1"));

        var response = await server.Anna.ScanAsync(TestImages.Png());

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal(ProblemTypes.OutboundBlocked, await response.ProblemTypeAsync());
    }

    [Fact]
    public async Task Scan_KeinAnbieter_LiefertAiNotConfigured()
    {
        await using var server = await ApiTestServer.StartAsync(postgres, ScanKit.AllowLoopback);

        var response = await server.Anna.ScanAsync(TestImages.Png());

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(ProblemTypes.AiNotConfigured, await response.ProblemTypeAsync());
    }

    [Fact]
    public async Task Scan_FremderNutzer_NutztDenZugangVonAnnaNicht()
    {
        _ai.AnswerChat("""{"items":[]}""");
        await using var server = await StartWithOwnAiAsync();

        var response = await server.Bert.ScanAsync(TestImages.Png());

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(ProblemTypes.AiNotConfigured, await response.ProblemTypeAsync());
        Assert.Empty(_ai.LogEntries);
    }

    [Fact]
    public async Task Scan_OhneAnmeldung_Liefert401()
    {
        await using var server = await StartWithOwnAiAsync();
        using var anonymous = server.Anonymous();

        var response = await anonymous.ScanAsync(TestImages.Png());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
