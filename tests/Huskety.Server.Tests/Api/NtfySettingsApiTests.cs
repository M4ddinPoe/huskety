using System.Net;
using System.Net.Http.Json;
using Huskety.Contracts;
using Huskety.Server.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.Server.Tests.Api;

[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class NtfySettingsApiTests(PostgresFixture postgres)
{
    private const string _token = "tk_geheimes-ntfy-token";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static Task<HttpResponseMessage> PutAsync(HttpClient client, string json) =>
        client.PutAsync(ApiRoutes.AccountNtfy, new StringContent(json, System.Text.Encoding.UTF8, "application/json"), Ct);

    [Fact]
    public async Task Get_OhneAnbindung_LiefertNotFound()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);

        var response = await server.Anna.GetApiAsync(ApiRoutes.AccountNtfy);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Put_MitToken_TokenNieInDerAntwort()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);

        var put = await PutAsync(server.Anna, $$"""{"serverUrl":"https://ntfy.example","topic":"anna-1","token":"{{_token}}","hideTitle":true}""");
        var putBody = await put.Content.ReadAsStringAsync(Ct);
        var getBody = await (await server.Anna.GetApiAsync(ApiRoutes.AccountNtfy)).Content.ReadAsStringAsync(Ct);
        var settings = await server.Anna.GetApiAsync(ApiRoutes.AccountNtfy).ReadAsync<NtfySettingsResponse>();

        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        Assert.DoesNotContain(_token, putBody, StringComparison.Ordinal);
        Assert.DoesNotContain(_token, getBody, StringComparison.Ordinal);
        Assert.Equal(new NtfySettingsResponse("https://ntfy.example", "https://ntfy.example", "anna-1", true, true, null), settings);
    }

    [Fact]
    public async Task Put_MitToken_SpeichertEsNurVerschluesselt()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);

        await PutAsync(server.Anna, $$"""{"serverUrl":"https://ntfy.example","topic":"anna","token":"{{_token}}"}""");

        await using var scope = server.Services.CreateAsyncScope();
        var anna = (await scope.ServiceProvider.GetRequiredService<IUserRepository>().ListAsync(Ct)).Single(user => user.UserName == "anna");
        var stored = await scope.ServiceProvider.GetRequiredService<INtfySettingsStore>().FindAsync(anna.Id, Ct);
        var protector = scope.ServiceProvider.GetRequiredService<ISecretProtector>();
        Assert.NotNull(stored?.ProtectedToken);
        Assert.DoesNotContain(_token, stored.ProtectedToken, StringComparison.Ordinal);
        Assert.Equal(_token, protector.Unprotect(stored.ProtectedToken));
    }

    [Fact]
    public async Task Put_OhneToken_BehaeltGespeichertesTokenUndLeeresTokenEntferntEs()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        await PutAsync(server.Anna, $$"""{"serverUrl":"https://ntfy.example","topic":"anna","token":"{{_token}}"}""");

        var kept = await PutAsync(server.Anna, """{"serverUrl":"https://ntfy.example","topic":"neu"}""").ReadAsync<NtfySettingsResponse>();
        var removed = await PutAsync(server.Anna, """{"serverUrl":"https://ntfy.example","topic":"neu","token":""}""")
            .ReadAsync<NtfySettingsResponse>();

        Assert.True(kept.HasToken);
        Assert.Equal("neu", kept.Topic);
        Assert.False(removed.HasToken);
    }

    [Theory]
    [InlineData("""{"serverUrl":"https://ntfy.example"}""")]
    [InlineData("""{"serverUrl":"https://ntfy.example","topic":""}""")]
    [InlineData("""{"serverUrl":"https://ntfy.example","topic":"mit leerzeichen"}""")]
    [InlineData("""{"serverUrl":"ftp://ntfy.example","topic":"anna"}""")]
    [InlineData("""{"serverUrl":"https://nutzer:pw@ntfy.example","topic":"anna"}""")]
    [InlineData("""{"serverUrl":"ntfy.example","topic":"anna"}""")]
    [InlineData("""{"topic":"anna"}""")]
    [InlineData("""{"serverUrl":"https://ntfy.example","topic":"anna","token":"mit leerzeichen"}""")]
    [InlineData("""{"serverUrl":"https://ntfy.example","topic":"anna","lastError":"x"}""")]
    [InlineData("""{"serverUrl":"https://ntfy.example","topic":"anna","hideTitle":"ja"}""")]
    public async Task Put_Ungueltig_LiefertBadRequest(string json)
    {
        await using var server = await ApiTestServer.StartAsync(postgres);

        var response = await PutAsync(server.Anna, json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await server.Anna.GetApiAsync(ApiRoutes.AccountNtfy)).StatusCode);
    }

    [Fact]
    public async Task Put_OhneServerUrlMitStandardadresse_NutztDieStandardadresse()
    {
        var settings = new Dictionary<string, string?> { ["HUSKETY_NTFY_DEFAULT_URL"] = "https://ntfy.standard.example" };
        await using var server = await ApiTestServer.StartAsync(postgres, settings);

        var response = await PutAsync(server.Anna, """{"topic":"anna"}""").ReadAsync<NtfySettingsResponse>();

        Assert.Null(response.ServerUrl);
        Assert.Equal("https://ntfy.standard.example", response.EffectiveServerUrl);
    }

    [Fact]
    public async Task Delete_Anbindung_EntferntSieUndDanachNotFound()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        await PutAsync(server.Anna, """{"serverUrl":"https://ntfy.example","topic":"anna"}""");

        var first = await server.Anna.DeleteApiAsync(ApiRoutes.AccountNtfy);
        var second = await server.Anna.DeleteApiAsync(ApiRoutes.AccountNtfy);

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, second.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await server.Anna.GetApiAsync(ApiRoutes.AccountNtfy)).StatusCode);
    }

    [Fact]
    public async Task Anbindung_FremderNutzer_KannSieWederLesenNochLoeschenNochTesten()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        await PutAsync(server.Anna, $$"""{"serverUrl":"https://ntfy.example","topic":"anna","token":"{{_token}}"}""");

        Assert.Equal(HttpStatusCode.NotFound, (await server.Bert.GetApiAsync(ApiRoutes.AccountNtfy)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await server.Bert.DeleteApiAsync(ApiRoutes.AccountNtfy)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await server.Bert.PostEmptyAsync(ApiRoutes.AccountNtfyTest)).StatusCode);
        Assert.Equal("anna", (await server.Anna.GetApiAsync(ApiRoutes.AccountNtfy).ReadAsync<NtfySettingsResponse>()).Topic);
    }

    [Theory]
    [InlineData("GET", ApiRoutes.AccountNtfy)]
    [InlineData("PUT", ApiRoutes.AccountNtfy)]
    [InlineData("DELETE", ApiRoutes.AccountNtfy)]
    [InlineData("POST", ApiRoutes.AccountNtfyTest)]
    public async Task Endpunkt_OhneAnmeldung_LiefertUnauthorized(string method, string url)
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        using var anonymous = server.Anonymous();

        var response = await anonymous.SendAsync(new HttpRequestMessage(new HttpMethod(method), url), Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Put_ZweiGleichzeitigeErsteAnbindungen_BeideGelingen()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);

        var responses = await Task.WhenAll(
            PutAsync(server.Anna, """{"serverUrl":"https://ntfy.example","topic":"eins"}"""),
            PutAsync(server.Anna, """{"serverUrl":"https://ntfy.example","topic":"zwei"}"""));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        var topic = (await server.Anna.GetFromJsonAsync<NtfySettingsResponse>(ApiRoutes.AccountNtfy, Ct))!.Topic;
        Assert.True(topic is "eins" or "zwei", topic);
    }
}
