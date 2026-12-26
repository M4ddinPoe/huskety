using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Huskety.Contracts;

namespace Huskety.Server.Tests.Api;

[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed partial class AccessTokenApiTests(PostgresFixture postgres)
{
    private static readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [GeneratedRegex("^hky_[A-Za-z0-9]{32}$")]
    private static partial Regex TokenFormat();

    private static async Task<CreatedAccessTokenResponse> CreateAsync(
        HttpClient client, string name = "Skript", string? access = null, DateTimeOffset? expiresAt = null) =>
        await (await client.PostAsJsonAsync(ApiRoutes.AccessTokens, new CreateAccessTokenRequest(name, access, expiresAt), _ct))
            .ReadAsync<CreatedAccessTokenResponse>();

    private static HttpClient WithToken(ApiTestServer server, string token)
    {
        var client = server.Anonymous();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    [Fact]
    public async Task Post_GueltigerName_LiefertTokenImFormatEinmalig()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);

        var created = await CreateAsync(server.Anna, "Home Assistant");
        var list = await server.Anna.GetApiAsync(ApiRoutes.AccessTokens).ReadAsync<List<AccessTokenResponse>>();

        Assert.Matches(TokenFormat(), created.Token);
        var listed = Assert.Single(list);
        Assert.Equal(("Home Assistant", AccessLevels.Read, null), (listed.Name, listed.Access, listed.LastUsedAt));
        Assert.DoesNotContain(created.Token, await (await server.Anna.GetApiAsync(ApiRoutes.AccessTokens)).Content.ReadAsStringAsync(_ct));
    }

    [Fact]
    public async Task Get_MitLeseToken_LiefertDatenUndMerktSichDieNutzung()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        await server.Anna.NewListAsync("Einkauf");
        var created = await CreateAsync(server.Anna);
        using var client = WithToken(server, created.Token);

        var lists = await client.GetApiAsync(ApiRoutes.Lists).ReadAsync<Page<ListResponse>>();
        var listed = (await server.Anna.GetApiAsync(ApiRoutes.AccessTokens).ReadAsync<List<AccessTokenResponse>>()).Single();

        Assert.Single(lists.Items);
        Assert.NotNull(listed.LastUsedAt);
    }

    [Fact]
    public async Task Post_MitLeseToken_WirdMitForbiddenAbgewiesen()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var created = await CreateAsync(server.Anna, access: AccessLevels.Read);
        using var client = WithToken(server, created.Token);

        var response = await client.PostAsJsonAsync(ApiRoutes.Folders, new CreateFolderRequest(null, "Neu", null), _ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Empty((await server.Anna.GetApiAsync(ApiRoutes.Folders).ReadAsync<Page<FolderResponse>>()).Items);
    }

    [Fact]
    public async Task Post_MitSchreibToken_LegtDatenAn()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var created = await CreateAsync(server.Anna, access: AccessLevels.ReadWrite);
        using var client = WithToken(server, created.Token);

        var folder = await client.NewFolderAsync("Neu");

        Assert.Equal("Neu", folder.Name);
    }

    [Fact]
    public async Task Delete_WiderrufenesToken_WirdSofortAbgewiesen()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var created = await CreateAsync(server.Anna, access: AccessLevels.ReadWrite);
        using var client = WithToken(server, created.Token);
        Assert.Equal(HttpStatusCode.OK, (await client.GetApiAsync(ApiRoutes.Folders)).StatusCode);

        var revoked = await server.Anna.DeleteApiAsync($"{ApiRoutes.AccessTokens}/{created.Details.Id}");

        Assert.Equal(HttpStatusCode.NoContent, revoked.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetApiAsync(ApiRoutes.Folders)).StatusCode);
        Assert.Empty(await server.Anna.GetApiAsync(ApiRoutes.AccessTokens).ReadAsync<List<AccessTokenResponse>>());
    }

    [Fact]
    public async Task Get_AbgelaufenesToken_WirdAbgewiesen()
    {
        var clock = new SkippingTimeProvider();
        await using var server = await ApiTestServer.StartAsync(postgres, clock);
        var created = await CreateAsync(server.Anna, expiresAt: clock.GetUtcNow().AddDays(1));
        using var client = WithToken(server, created.Token);
        Assert.Equal(HttpStatusCode.OK, (await client.GetApiAsync(ApiRoutes.Folders)).StatusCode);

        clock.Advance(TimeSpan.FromDays(2));

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetApiAsync(ApiRoutes.Folders)).StatusCode);
    }

    [Fact]
    public async Task Delete_FremdesToken_LiefertNotFoundUndLaesstEsGueltig()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var created = await CreateAsync(server.Anna);
        using var client = WithToken(server, created.Token);

        var response = await server.Bert.DeleteApiAsync($"{ApiRoutes.AccessTokens}/{created.Details.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetApiAsync(ApiRoutes.Folders)).StatusCode);
    }

    [Fact]
    public async Task Get_TokensAndererNutzer_SindNichtSichtbar()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        await CreateAsync(server.Anna);

        var list = await server.Bert.GetApiAsync(ApiRoutes.AccessTokens).ReadAsync<List<AccessTokenResponse>>();

        Assert.Empty(list);
    }

    [Theory]
    [InlineData("", null, null)]
    [InlineData("   ", null, null)]
    [InlineData("Name", "admin", null)]
    [InlineData("Name", null, "2000-01-01T00:00:00Z")]
    public async Task Post_Ungueltig_LiefertBadRequest(string name, string? access, string? expiresAt)
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        DateTimeOffset? expiry = expiresAt is null ? null : DateTimeOffset.Parse(expiresAt, System.Globalization.CultureInfo.InvariantCulture);

        var response = await server.Anna.PostAsJsonAsync(ApiRoutes.AccessTokens, new CreateAccessTokenRequest(name, access, expiry), _ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ProblemTypes.Validation, await response.ProblemTypeAsync());
    }

    [Fact]
    public async Task Post_ZuLangerName_LiefertBadRequest()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);

        var response = await server.Anna.PostAsJsonAsync(
            ApiRoutes.AccessTokens, new CreateAccessTokenRequest(new string('x', 101)), _ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("GET", "/api/v1/auth/tokens")]
    [InlineData("POST", "/api/v1/auth/tokens")]
    [InlineData("DELETE", "/api/v1/auth/tokens/00000000-0000-0000-0000-000000000001")]
    [InlineData("GET", "/api/v1/auth/sessions")]
    [InlineData("DELETE", "/api/v1/auth/sessions/00000000-0000-0000-0000-000000000001")]
    [InlineData("POST", "/api/v1/auth/change-password")]
    public async Task Verwaltung_MitSchreibToken_WirdAbgewiesen(string method, string url)
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var created = await CreateAsync(server.Anna, access: AccessLevels.ReadWrite);
        using var client = WithToken(server, created.Token);
        using var request = new HttpRequestMessage(new HttpMethod(method), url);
        if (method == "POST")
        {
            request.Content = JsonContent.Create(new { name = "x", currentPassword = "a", newPassword = "b" });
        }

        var response = await client.SendAsync(request, _ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Verwaltungsseite_MitToken_IstNichtErreichbar()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var created = await CreateAsync(server.Anna, access: AccessLevels.ReadWrite);
        using var client = WithToken(server, created.Token);

        var response = await client.GetAsync("/admin", _ct);

        Assert.Contains("/admin/login", response.RequestMessage!.RequestUri!.AbsolutePath, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Get_UnbekanntesToken_WirdAbgewiesen()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        using var client = WithToken(server, "hky_" + new string('a', 32));

        var response = await client.GetApiAsync(ApiRoutes.Folders);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
