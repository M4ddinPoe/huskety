using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Huskety.Contracts;

namespace Huskety.Server.Tests;

/// <summary>Sperren, Zuruecksetzen und Passwortwechsel gegen echtes PostgreSQL, gesehen von API und Verwaltung.</summary>
[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class AccountSessionTests(PostgresFixture postgres)
{
    private const string _adminPassword = "ein-langes-passwort";
    private const string _newPassword = "ein-neues-passwort";

    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    private async Task<TestServerFactory> StartWithAdminAsync()
    {
        var factory = new TestServerFactory(await postgres.CreateDatabaseAsync(), useRealBootstrap: true);
        var code = (await File.ReadAllTextAsync(factory.SetupCodeFile, _ct)).Trim();
        using var client = factory.CreateClient();
        await client.PostAsJsonAsync(ApiRoutes.Setup, new SetupRequest(code, "admin", _adminPassword), _ct);
        return factory;
    }

    private static async Task<AdminWebClient> SignedInAdminAsync(TestServerFactory factory)
    {
        var admin = new AdminWebClient(factory);
        await admin.LoginAsync("admin", _adminPassword);
        return admin;
    }

    private async Task<string> CreateAccountAsync(AdminWebClient admin, string userName)
    {
        using var response = await admin.PostAsync("/admin", "/admin?handler=Create", ("NewUserName", userName));
        return AdminWebClient.OneTimePasswordFrom(await response.Content.ReadAsStringAsync(_ct))!;
    }

    private async Task<HttpClient> ApiSessionAsync(TestServerFactory factory, string userName, string password)
    {
        var client = factory.CreateClient();
        var login = await client.PostAsJsonAsync(ApiRoutes.Login, new LoginRequest(userName, password), _ct);
        var body = await login.Content.ReadFromJsonAsync<LoginResponse>(_ct);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.Token);
        return client;
    }

    private async Task<HttpClient> ReadyUserSessionAsync(TestServerFactory factory, AdminWebClient admin, string userName)
    {
        var oneTime = await CreateAccountAsync(admin, userName);
        var client = await ApiSessionAsync(factory, userName, oneTime);
        using var change = await client.PostAsJsonAsync(ApiRoutes.ChangePassword, new ChangePasswordRequest(oneTime, _newPassword), _ct);
        Assert.Equal(HttpStatusCode.NoContent, change.StatusCode);
        return client;
    }

    [Fact]
    public async Task Einmalpasswort_BisZumWechsel_AntwortetMit403UndProblemType()
    {
        await using var factory = await StartWithAdminAsync();
        using var admin = await SignedInAdminAsync(factory);
        var oneTime = await CreateAccountAsync(admin, "anna");
        using var client = await ApiSessionAsync(factory, "anna", oneTime);

        using var before = await client.GetAsync(ApiRoutes.Me, _ct);
        using var change = await client.PostAsJsonAsync(ApiRoutes.ChangePassword, new ChangePasswordRequest(oneTime, _newPassword), _ct);
        using var after = await client.GetAsync(ApiRoutes.Me, _ct);

        Assert.Equal(HttpStatusCode.Forbidden, before.StatusCode);
        Assert.Contains(ProblemTypes.PasswordChangeRequired, await before.Content.ReadAsStringAsync(_ct), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.NoContent, change.StatusCode);
        Assert.Equal(HttpStatusCode.OK, after.StatusCode);
    }

    [Fact]
    public async Task Login_MitEinmalPasswort_MeldetPasswortwechselAn()
    {
        await using var factory = await StartWithAdminAsync();
        using var admin = await SignedInAdminAsync(factory);
        var oneTime = await CreateAccountAsync(admin, "anna");
        using var client = factory.CreateClient();

        using var login = await client.PostAsJsonAsync(ApiRoutes.Login, new LoginRequest("anna", oneTime), _ct);

        Assert.True((await login.Content.ReadFromJsonAsync<LoginResponse>(_ct))?.MustChangePassword);
    }

    [Fact]
    public async Task Sperren_BeendetSitzungenSofortUndVerhindertNeueAnmeldung()
    {
        await using var factory = await StartWithAdminAsync();
        using var admin = await SignedInAdminAsync(factory);
        using var user = await ReadyUserSessionAsync(factory, admin, "anna");
        var id = AdminWebClient.AccountIdFrom(await admin.GetHtmlAsync("/admin"), "anna");
        using var before = await user.GetAsync(ApiRoutes.Me, _ct);

        await admin.PostAsync("/admin", $"/admin?handler=Lock&id={id}");

        using var after = await user.GetAsync(ApiRoutes.Me, _ct);
        using var login = await user.PostAsJsonAsync(ApiRoutes.Login, new LoginRequest("anna", _newPassword), _ct);
        Assert.Equal(HttpStatusCode.OK, before.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
    }

    [Fact]
    public async Task Zuruecksetzen_BeendetSitzungenUndAltesPasswortGiltNicht()
    {
        await using var factory = await StartWithAdminAsync();
        using var admin = await SignedInAdminAsync(factory);
        using var user = await ReadyUserSessionAsync(factory, admin, "anna");
        var id = AdminWebClient.AccountIdFrom(await admin.GetHtmlAsync("/admin"), "anna");

        using var reset = await admin.PostAsync("/admin", $"/admin?handler=Reset&id={id}");

        using var after = await user.GetAsync(ApiRoutes.Me, _ct);
        using var oldLogin = await user.PostAsJsonAsync(ApiRoutes.Login, new LoginRequest("anna", _newPassword), _ct);
        var oneTime = AdminWebClient.OneTimePasswordFrom(await reset.Content.ReadAsStringAsync(_ct));
        using var newLogin = await user.PostAsJsonAsync(ApiRoutes.Login, new LoginRequest("anna", oneTime!), _ct);
        Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, oldLogin.StatusCode);
        Assert.Equal(HttpStatusCode.OK, newLogin.StatusCode);
    }

    [Fact]
    public async Task Loeschen_EntferntKontoUndSitzungen()
    {
        await using var factory = await StartWithAdminAsync();
        using var admin = await SignedInAdminAsync(factory);
        using var user = await ReadyUserSessionAsync(factory, admin, "anna");
        var id = AdminWebClient.AccountIdFrom(await admin.GetHtmlAsync("/admin"), "anna");
        var deletePage = $"/admin/delete?id={id}";

        await admin.PostAsync(deletePage, deletePage, ("Confirmation", "anna"));

        using var after = await user.GetAsync(ApiRoutes.Me, _ct);
        using var login = await user.PostAsJsonAsync(ApiRoutes.Login, new LoginRequest("anna", _newPassword), _ct);
        Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
    }

    [Fact]
    public async Task Herabstufen_BeendetOffeneVerwaltungsSitzung()
    {
        await using var factory = await StartWithAdminAsync();
        using var first = await SignedInAdminAsync(factory);
        var oneTime = await CreateAccountAsync(first, "boss");
        using var bossApi = await ApiSessionAsync(factory, "boss", oneTime);
        await bossApi.PostAsJsonAsync(ApiRoutes.ChangePassword, new ChangePasswordRequest(oneTime, _newPassword), _ct);
        var bossId = AdminWebClient.AccountIdFrom(await first.GetHtmlAsync("/admin"), "boss");
        await first.PostAsync("/admin", $"/admin?handler=Role&id={bossId}&role=Admin");
        using var boss = new AdminWebClient(factory);
        await boss.LoginAsync("boss", _newPassword);
        using var open = await boss.GetAsync("/admin");

        await first.PostAsync("/admin", $"/admin?handler=Role&id={bossId}&role=User");

        using var closed = await boss.GetAsync("/admin");
        Assert.Equal(HttpStatusCode.OK, open.StatusCode);
        Assert.True(AdminWebClient.IsRedirectTo(closed, "/admin/login"));
    }

    [Fact]
    public async Task Verwaltung_MitEinmalPasswort_FuehrtZuerstAufPasswortAendern()
    {
        await using var factory = await StartWithAdminAsync();
        using var first = await SignedInAdminAsync(factory);
        var oneTime = await CreateAccountAsync(first, "boss");
        var bossId = AdminWebClient.AccountIdFrom(await first.GetHtmlAsync("/admin"), "boss");
        await first.PostAsync("/admin", $"/admin?handler=Role&id={bossId}&role=Admin");
        using var boss = new AdminWebClient(factory);

        using var login = await boss.LoginAsync("boss", oneTime);
        using var index = await boss.GetAsync("/admin");

        Assert.True(AdminWebClient.IsRedirectTo(login, "/Admin/ChangePassword"));
        Assert.True(AdminWebClient.IsRedirectTo(index, "/Admin/ChangePassword"));
    }
}
