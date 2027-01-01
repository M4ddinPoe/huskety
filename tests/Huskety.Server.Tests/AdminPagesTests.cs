using System.Net;
using System.Net.Http.Json;
using Huskety.Contracts;

namespace Huskety.Server.Tests;

/// <summary>Verwaltungsseite unter /admin gegen echtes PostgreSQL: Rechte, Antiforgery, Konten anlegen.</summary>
[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class AdminPagesTests(PostgresFixture postgres)
{
    private const string _adminPassword = "ein-langes-passwort";

    private async Task<TestServerFactory> StartWithAdminAsync()
    {
        var factory = new TestServerFactory(await postgres.CreateDatabaseAsync(), useRealBootstrap: true);
        using var client = factory.CreateClient();
        var code = (await File.ReadAllTextAsync(factory.SetupCodeFile, TestContext.Current.CancellationToken)).Trim();
        var setup = await client.PostAsJsonAsync(
            ApiRoutes.Setup, new SetupRequest(code, "admin", _adminPassword), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, setup.StatusCode);
        return factory;
    }

    private static async Task<AdminWebClient> SignedInAdminAsync(TestServerFactory factory)
    {
        var admin = new AdminWebClient(factory);
        var login = await admin.LoginAsync("admin", _adminPassword);
        Assert.True(AdminWebClient.IsRedirectTo(login, "/Admin"), "Admin-Anmeldung sollte weiterleiten.");
        return admin;
    }

    /// <summary>Legt ein Konto an, ruft das Einmal-Passwort ab und gibt es zurueck.</summary>
    private static async Task<string> CreateAccountAsync(AdminWebClient admin, string userName)
    {
        using var response = await admin.PostAsync("/admin", "/admin?handler=Create", ("NewUserName", userName));
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        return AdminWebClient.OneTimePasswordFrom(html) ?? throw new InvalidOperationException("Kein Einmal-Passwort.");
    }

    [Fact]
    public async Task Admin_OhneAnmeldung_LeitetAufLoginUm()
    {
        await using var factory = await StartWithAdminAsync();
        using var anonymous = new AdminWebClient(factory);

        using var response = await anonymous.GetAsync("/admin");

        Assert.True(AdminWebClient.IsRedirectTo(response, "/admin/login"));
    }

    [Theory]
    [InlineData("es", "Nombre de usuario")]
    [InlineData("fr", "Mot de passe")]
    [InlineData("it", "Nome utente")]
    [InlineData("da", "Brugernavn")]
    [InlineData("nb", "Brukernavn")]
    [InlineData("nn", "Brukernavn")]
    public async Task Login_SpracheDesBrowsers_ZeigtUebersetzteSeite(string language, string expected)
    {
        await using var factory = await StartWithAdminAsync();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd(language);

        var html = await client.GetStringAsync("/admin/login", TestContext.Current.CancellationToken);

        Assert.Contains(expected, WebUtility.HtmlDecode(html), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Login_NutzerOhneAdminRolle_BekommtKeinenZugangUndDieselbeMeldung()
    {
        await using var factory = await StartWithAdminAsync();
        using var admin = await SignedInAdminAsync(factory);
        var password = await CreateAccountAsync(admin, "anna");
        using var user = new AdminWebClient(factory);
        using var other = new AdminWebClient(factory);
        using var wrong = await other.LoginAsync("admin", "falsches-passwort-123");

        using var response = await user.LoginAsync("anna", password);
        using var again = await user.GetAsync("/admin");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var wrongText = await wrong.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Contains("Sign-in failed", text, StringComparison.Ordinal);
        Assert.Contains("Sign-in failed", wrongText, StringComparison.Ordinal);
        Assert.True(AdminWebClient.IsRedirectTo(again, "/admin/login"));
    }

    [Fact]
    public async Task Post_OhneAntiforgeryToken_WirdAbgewiesen()
    {
        await using var factory = await StartWithAdminAsync();
        using var admin = await SignedInAdminAsync(factory);

        using var response = await admin.PostWithTokenAsync("/admin?handler=Create", null, ("NewUserName", "anna"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.DoesNotContain("anna", await admin.GetHtmlAsync("/admin"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Index_ZeigtKontenAberKeineAufgabeninhalte()
    {
        await using var factory = await StartWithAdminAsync();
        using var admin = await SignedInAdminAsync(factory);
        await CreateAccountAsync(admin, "anna");

        var html = await admin.GetHtmlAsync("/admin");

        Assert.Contains("anna", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<script", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Register", html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Anlegen_NameInAndererSchreibweiseVergeben_ZeigtMeldung()
    {
        await using var factory = await StartWithAdminAsync();
        using var admin = await SignedInAdminAsync(factory);
        await CreateAccountAsync(admin, "Maddin");

        using var response = await admin.PostAsync("/admin", "/admin?handler=Create", ("NewUserName", "maddin"));

        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Contains("already taken", html, StringComparison.Ordinal);
        Assert.Null(AdminWebClient.OneTimePasswordFrom(html));
    }

    [Fact]
    public async Task Sperren_EigenesKonto_WirdAbgewiesen()
    {
        await using var factory = await StartWithAdminAsync();
        using var admin = await SignedInAdminAsync(factory);
        var id = AdminWebClient.AccountIdFrom(await admin.GetHtmlAsync("/admin"), "admin");

        using var response = await admin.PostAsync("/admin", $"/admin?handler=Lock&id={id}");

        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Contains("your own account", html, StringComparison.Ordinal);
        using var stillIn = await admin.GetAsync("/admin");
        Assert.Equal(HttpStatusCode.OK, stillIn.StatusCode);
    }

    [Fact]
    public async Task Loeschen_NurMitEingetipptemNamen()
    {
        await using var factory = await StartWithAdminAsync();
        using var admin = await SignedInAdminAsync(factory);
        await CreateAccountAsync(admin, "anna");
        var id = AdminWebClient.AccountIdFrom(await admin.GetHtmlAsync("/admin"), "anna");
        var deletePage = $"/admin/delete?id={id}";

        using var wrong = await admin.PostAsync(deletePage, deletePage, ("Confirmation", "ann"));
        var stillThere = await admin.GetHtmlAsync("/admin");
        using var right = await admin.PostAsync(deletePage, deletePage, ("Confirmation", "ANNA"));
        var gone = await admin.GetHtmlAsync("/admin");

        Assert.Equal(HttpStatusCode.OK, wrong.StatusCode);
        Assert.Contains("<td>anna</td>", stillThere, StringComparison.Ordinal);
        Assert.True(AdminWebClient.IsRedirectTo(right, "/Admin"));
        Assert.DoesNotContain("<td>anna</td>", gone, StringComparison.Ordinal);
    }
}
