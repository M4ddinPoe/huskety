using System.Net;
using Huskety.Contracts;
using Huskety.Server.Application.Scan;
using Huskety.Server.Tests.Scan;
using WireMock.Server;
using static Huskety.Server.Tests.Api.AccountAiKit;

namespace Huskety.Server.Tests.Api;

/// <summary>POST /api/v1/scan: Pruefung von Formular und Bild, bevor die KI gefragt wird.</summary>
[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class ScanImageApiTests(PostgresFixture postgres) : IDisposable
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
    public async Task Scan_ZuGrossesBild_LiefertImageTooLargeOhneAufruf()
    {
        await using var server = await StartWithOwnAiAsync();

        var response = await server.Anna.ScanAsync(TestImages.TooLarge());

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        Assert.Equal(ProblemTypes.ImageTooLarge, await response.ProblemTypeAsync());
        Assert.Empty(_ai.LogEntries);
    }

    [Fact]
    public async Task Scan_BildMitGenau5MB_WirdAngenommen()
    {
        _ai.AnswerChat("""{"items":[]}""");
        await using var server = await StartWithOwnAiAsync();

        var response = await server.Anna.ScanAsync(TestImages.Png(ScanImage.MaxBytes));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Scan_FalschesBild_LiefertUnsupportedImageOhneAufruf()
    {
        await using var server = await StartWithOwnAiAsync();

        // Die Angabe des Clients zaehlt nicht, nur der Inhalt.
        var response = await server.Anna.ScanAsync(TestImages.Gif(), mediaType: "image/png");

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
        Assert.Equal(ProblemTypes.UnsupportedImage, await response.ProblemTypeAsync());
        Assert.Empty(_ai.LogEntries);
    }

    [Fact]
    public async Task Scan_LeeresBild_LiefertUnsupportedImage()
    {
        await using var server = await StartWithOwnAiAsync();

        var response = await server.Anna.ScanAsync([]);

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
        Assert.Equal(ProblemTypes.UnsupportedImage, await response.ProblemTypeAsync());
    }

    [Fact]
    public async Task Scan_OhneFeldImage_LiefertValidation()
    {
        await using var server = await StartWithOwnAiAsync();

        var response = await server.Anna.ScanAsync(TestImages.Png(), field: "foto");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ProblemTypes.Validation, await response.ProblemTypeAsync());
    }

    [Fact]
    public async Task Scan_KeinFormular_LiefertValidation()
    {
        await using var server = await StartWithOwnAiAsync();

        using var content = new ByteArrayContent(TestImages.Png());
        var response = await server.Anna.PostAsync(ApiRoutes.Scan, content, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ProblemTypes.Validation, await response.ProblemTypeAsync());
    }
}
