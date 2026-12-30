using System.Net;
using Huskety.Contracts;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;
using static Huskety.Server.Tests.Api.AccountAiKit;

namespace Huskety.Server.Tests.Api;

/// <summary>POST /api/v1/account/ai/test gegen einen KI-Ersatz (WireMock.Net) auf 127.0.0.1, freigegeben per HUSKETY_OUTBOUND_ALLOW.</summary>
[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class AccountAiTestApiTests(PostgresFixture postgres) : IDisposable
{
    private static readonly Dictionary<string, string?> _allowLoopback = new() { ["HUSKETY_OUTBOUND_ALLOW"] = "127.0.0.1" };

    private readonly WireMockServer _ai = WireMockServer.Start();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private string OwnUrl => $"http://127.0.0.1:{_ai.Port}/eigen/v1";

    private string AdminUrl => $"http://127.0.0.1:{_ai.Port}/admin/v1";

    public void Dispose() => _ai.Stop();

    private void Answer(string path, int status) =>
        _ai.Given(Request.Create().WithPath(path).UsingGet()).RespondWith(Response.Create().WithStatusCode(status));

    [Fact]
    public async Task Test_EigenerZugang_GehtVorDemDesAdmins()
    {
        Answer("/eigen/v1/models", 200);
        await using var server = await ApiTestServer.StartAsync(postgres, _allowLoopback);
        await server.SaveAdminAiAsync(AdminUrl, allowOwn: true);
        await server.Anna.PutAiAsync(OwnJson(OwnUrl));

        var response = await server.Anna.PostEmptyAsync(ApiRoutes.AccountAiTest);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var request = Assert.Single(_ai.LogEntries).RequestMessage!;
        Assert.Equal("/eigen/v1/models", request.Path);
        Assert.Equal($"Bearer {Key}", request.Headers!["Authorization"].Single());
    }

    [Fact]
    public async Task Test_SchalterNachDemSpeichernAbgeschaltet_PrueftDenAdminZugangUndLoeschenGehtNoch()
    {
        Answer("/admin/v1/models", 200);
        await using var server = await ApiTestServer.StartAsync(postgres, _allowLoopback);
        await server.Anna.PutAiAsync(OwnJson(OwnUrl));
        await server.SaveAdminAiAsync(AdminUrl, allowOwn: false);

        var source = (await server.Anna.GetApiAsync(ApiRoutes.AccountAi).ReadAsync<AccountAiResponse>()).Source;
        var test = await server.Anna.PostEmptyAsync(ApiRoutes.AccountAiTest);
        var delete = await server.Anna.DeleteApiAsync(ApiRoutes.AccountAi);

        Assert.Equal(AiSources.Admin, source);
        Assert.Equal(HttpStatusCode.NoContent, test.StatusCode);
        var request = Assert.Single(_ai.LogEntries).RequestMessage!;
        Assert.Equal("/admin/v1/models", request.Path);
        Assert.Equal($"Bearer {AdminKey}", request.Headers!["Authorization"].Single());
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
    }

    [Theory]
    [InlineData(401, ProblemTypes.AiUnauthorized)]
    [InlineData(403, ProblemTypes.AiUnauthorized)]
    [InlineData(500, ProblemTypes.AiUnreachable)]
    public async Task Test_AnbieterLehntAb_LiefertProblemTypeOhneSchluessel(int status, string problemType)
    {
        Answer("/eigen/v1/models", status);
        await using var server = await ApiTestServer.StartAsync(postgres, _allowLoopback);
        await server.Anna.PutAiAsync(OwnJson(OwnUrl));

        var response = await server.Anna.PostEmptyAsync(ApiRoutes.AccountAiTest);

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Equal(problemType, await response.ProblemTypeAsync());
        Assert.DoesNotContain(Key, await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Test_NichtErreichbar_LiefertAiUnreachable()
    {
        await using var server = await ApiTestServer.StartAsync(postgres, _allowLoopback);
        var closedUrl = OwnUrl;
        _ai.Stop();
        await server.Anna.PutAiAsync(OwnJson(closedUrl));

        var response = await server.Anna.PostEmptyAsync(ApiRoutes.AccountAiTest);

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Equal(ProblemTypes.AiUnreachable, await response.ProblemTypeAsync());
    }

    [Fact]
    public async Task Test_GesperrteAdresse_LiefertOutboundBlocked()
    {
        await using var server = await ApiTestServer.StartAsync(postgres, _allowLoopback);
        await server.Anna.PutAiAsync(OwnJson("http://169.254.169.254/v1"));

        var response = await server.Anna.PostEmptyAsync(ApiRoutes.AccountAiTest);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal(ProblemTypes.OutboundBlocked, await response.ProblemTypeAsync());
        Assert.Empty(_ai.LogEntries);
    }

    [Fact]
    public async Task Test_KeinZugang_LiefertNotFound()
    {
        await using var server = await ApiTestServer.StartAsync(postgres, _allowLoopback);

        var response = await server.Anna.PostEmptyAsync(ApiRoutes.AccountAiTest);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(_ai.LogEntries);
    }

    [Fact]
    public async Task Test_FremderNutzer_NutztDenZugangVonAnnaNicht()
    {
        Answer("/eigen/v1/models", 200);
        await using var server = await ApiTestServer.StartAsync(postgres, _allowLoopback);
        await server.Anna.PutAiAsync(OwnJson(OwnUrl));

        var response = await server.Bert.PostEmptyAsync(ApiRoutes.AccountAiTest);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(_ai.LogEntries);
    }
}
