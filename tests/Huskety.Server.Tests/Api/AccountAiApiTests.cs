using System.Net;
using Huskety.Contracts;
using Huskety.Server.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using static Huskety.Server.Tests.Api.AccountAiKit;

namespace Huskety.Server.Tests.Api;

/// <summary>GET, PUT und DELETE /api/v1/account/ai gegen echtes PostgreSQL.</summary>
[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class AccountAiApiTests(PostgresFixture postgres)
{
    private const string _ownUrl = "https://ki.example/v1";
    private const string _adminUrl = "https://api.mistral.ai/v1";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Get_OhneZugaenge_LiefertQuelleNone()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);

        var response = await server.Anna.GetApiAsync(ApiRoutes.AccountAi).ReadAsync<AccountAiResponse>();

        Assert.Equal(new AccountAiResponse(null, null, HasKey: false, AiSources.None), response);
    }

    [Fact]
    public async Task Get_NurAdminZugang_LiefertQuelleAdminOhneSchluessel()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        await server.SaveAdminAiAsync(_adminUrl, allowOwn: true);

        var response = await server.Anna.GetApiAsync(ApiRoutes.AccountAi);
        var body = await response.Content.ReadAsStringAsync(Ct);

        Assert.Equal(new AccountAiResponse(null, null, HasKey: false, AiSources.Admin), await response.ReadAsync<AccountAiResponse>());
        Assert.DoesNotContain(AdminKey, body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Put_MitSchluessel_SchluesselNieInDerAntwortUndNurVerschluesselt()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        await server.SaveAdminAiAsync(_adminUrl, allowOwn: true);

        var put = await server.Anna.PutAiAsync(OwnJson(_ownUrl));
        var putBody = await put.Content.ReadAsStringAsync(Ct);
        var get = await server.Anna.GetApiAsync(ApiRoutes.AccountAi);
        var getBody = await get.Content.ReadAsStringAsync(Ct);

        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        Assert.DoesNotContain(Key, putBody, StringComparison.Ordinal);
        Assert.DoesNotContain(Key, getBody, StringComparison.Ordinal);
        Assert.Equal(new AccountAiResponse(_ownUrl, "eigenes-modell", HasKey: true, AiSources.Own), await get.ReadAsync<AccountAiResponse>());
        await using var scope = server.Services.CreateAsyncScope();
        var anna = (await scope.ServiceProvider.GetRequiredService<IUserRepository>().ListAsync(Ct)).Single(user => user.UserName == "anna");
        var stored = await scope.ServiceProvider.GetRequiredService<IOwnAiSettingsStore>().FindAsync(anna.Id, Ct);
        Assert.NotNull(stored?.ProtectedKey);
        Assert.DoesNotContain(Key, stored.ProtectedKey, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Put_OhneSchluessel_BehaeltIhnUndLeererSchluesselEntferntIhn()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        await server.Anna.PutAiAsync(OwnJson(_ownUrl));

        var kept = await server.Anna.PutAiAsync(OwnJson(_ownUrl, key: null)).ReadAsync<AccountAiResponse>();
        var removed = await server.Anna.PutAiAsync(OwnJson(_ownUrl, key: "")).ReadAsync<AccountAiResponse>();

        Assert.True(kept.HasKey);
        Assert.False(removed.HasKey);
    }

    [Theory]
    [InlineData("""{"baseUrl":"https://ki.example/v1"}""")]
    [InlineData("""{"baseUrl":"ftp://ki.example/v1","model":"m"}""")]
    [InlineData("""{"model":"m"}""")]
    [InlineData("""{"baseUrl":"https://ki.example/v1","model":"m","source":"own"}""")]
    [InlineData("""{"baseUrl":"https://ki.example/v1","model":"m","apiKey":"mit leerzeichen"}""")]
    public async Task Put_Ungueltig_LiefertBadRequest(string json)
    {
        await using var server = await ApiTestServer.StartAsync(postgres);

        var response = await server.Anna.PutAiAsync(json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Null((await server.Anna.GetApiAsync(ApiRoutes.AccountAi).ReadAsync<AccountAiResponse>()).Model);
    }

    [Fact]
    public async Task Put_EigeneZugaengeAbgeschaltet_LiefertOwnAiDisabled()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        await server.SaveAdminAiAsync(_adminUrl, allowOwn: false);

        var response = await server.Anna.PutAiAsync(OwnJson(_ownUrl));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(ProblemTypes.OwnAiDisabled, await response.ProblemTypeAsync());
        Assert.Null((await server.Anna.GetApiAsync(ApiRoutes.AccountAi).ReadAsync<AccountAiResponse>()).Model);
    }

    [Fact]
    public async Task Delete_EigenerZugang_EntferntIhnUndDanachNotFound()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        await server.Anna.PutAiAsync(OwnJson(_ownUrl));

        var first = await server.Anna.DeleteApiAsync(ApiRoutes.AccountAi);
        var second = await server.Anna.DeleteApiAsync(ApiRoutes.AccountAi);

        Assert.Equal((HttpStatusCode.NoContent, HttpStatusCode.NotFound), (first.StatusCode, second.StatusCode));
        Assert.Equal(AiSources.None, (await server.Anna.GetApiAsync(ApiRoutes.AccountAi).ReadAsync<AccountAiResponse>()).Source);
    }

    [Fact]
    public async Task Zugang_FremderNutzer_KannIhnWederLesenNochLoeschen()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        await server.Anna.PutAiAsync(OwnJson(_ownUrl));

        var bert = await server.Bert.GetApiAsync(ApiRoutes.AccountAi).ReadAsync<AccountAiResponse>();

        Assert.Equal(new AccountAiResponse(null, null, HasKey: false, AiSources.None), bert);
        Assert.Equal(HttpStatusCode.NotFound, (await server.Bert.DeleteApiAsync(ApiRoutes.AccountAi)).StatusCode);
        Assert.Equal(AiSources.Own, (await server.Anna.GetApiAsync(ApiRoutes.AccountAi).ReadAsync<AccountAiResponse>()).Source);
    }

    [Theory]
    [InlineData("GET", ApiRoutes.AccountAi)]
    [InlineData("PUT", ApiRoutes.AccountAi)]
    [InlineData("DELETE", ApiRoutes.AccountAi)]
    [InlineData("POST", ApiRoutes.AccountAiTest)]
    public async Task Endpunkt_OhneAnmeldung_LiefertUnauthorized(string method, string url)
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        using var anonymous = server.Anonymous();

        var response = await anonymous.SendAsync(new HttpRequestMessage(new HttpMethod(method), url), Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
