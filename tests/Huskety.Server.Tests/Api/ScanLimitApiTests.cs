using System.Net;
using Huskety.Contracts;
using Huskety.Server.Tests.Scan;
using WireMock.Server;
using static Huskety.Server.Tests.Api.AccountAiKit;

namespace Huskety.Server.Tests.Api;

/// <summary>Scan-Grenze (20 je Nutzer und Stunde) und Logs ohne Bild und erkannten Text.</summary>
[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class ScanLimitApiTests(PostgresFixture postgres) : IDisposable
{
    private const int _maxScans = 20;

    private readonly WireMockServer _ai = WireMockServer.Start();

    public void Dispose() => _ai.Stop();

    [Fact]
    public async Task Scan_Ueber20ScansInEinerStunde_Liefert429MitRetryAfterUndDanachWiederFrei()
    {
        _ai.AnswerChat("""{"items":[]}""");
        var clock = new AdvancingTimeProvider();
        await using var server = await ApiTestServer.StartOnAsync(await postgres.CreateDatabaseAsync(), clock, ScanKit.AllowLoopback);
        await server.Anna.PutAiAsync(OwnJson(_ai.BaseUrl()));
        for (var i = 0; i < _maxScans; i++)
        {
            Assert.Equal(HttpStatusCode.OK, (await server.Anna.ScanAsync(TestImages.Png())).StatusCode);
        }

        clock.Advance(TimeSpan.FromMinutes(15));
        var limited = await server.Anna.ScanAsync(TestImages.Png());
        var bert = await server.Bert.ScanAsync(TestImages.Png());
        var callsAtLimit = _ai.LogEntries.Count;
        clock.Advance(TimeSpan.FromMinutes(45));
        var later = await server.Anna.ScanAsync(TestImages.Png());

        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.Equal(ProblemTypes.ScanLimit, await limited.ProblemTypeAsync());
        Assert.Equal(TimeSpan.FromMinutes(45), limited.Headers.RetryAfter?.Delta);
        Assert.Equal(_maxScans, callsAtLimit);
        Assert.Equal(ProblemTypes.AiNotConfigured, await bert.ProblemTypeAsync());
        Assert.Equal(HttpStatusCode.OK, later.StatusCode);
    }

    [Fact]
    public async Task Scan_Logs_EnthaltenWederBildNochErkanntenTextNochSchluessel()
    {
        const string recognized = "Geheime-Notiz-vom-Zettel";
        _ai.AnswerChat($$"""{"items":[{"title":"{{recognized}}"}]}""");
        var logs = new CapturingLoggerProvider();
        await using var server = await ApiTestServer.StartOnAsync(
            await postgres.CreateDatabaseAsync(), settings: ScanKit.AllowLoopback, logger: logs);
        await server.Anna.PutAiAsync(OwnJson(_ai.BaseUrl()));
        var image = TestImages.Png();

        var scan = await server.Anna.ScanAsync(image).ReadAsync<ScanResponse>();

        Assert.Equal(recognized, Assert.Single(scan.Items).Title);
        var base64 = Convert.ToBase64String(image)[..24];
        Assert.NotEmpty(logs.Messages);
        Assert.All(logs.Messages, message =>
        {
            Assert.DoesNotContain(recognized, message, StringComparison.Ordinal);
            Assert.DoesNotContain(base64, message, StringComparison.Ordinal);
            Assert.DoesNotContain(Key, message, StringComparison.Ordinal);
        });
    }
}
