using System.Net;
using System.Net.Http.Json;
using Huskety.Contracts;
using Huskety.Domain.Accounts;
using Huskety.Server.Application;
using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Sync;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.Server.Tests.Status;

/// <summary>Statusseite /admin/status gegen echtes PostgreSQL: nur fuer Admins, nur Zahlen.</summary>
[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class AdminStatusPageTests(PostgresFixture postgres)
{
    private const string _password = "ein-langes-passwort";
    private static readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    private async Task<TestServerFactory> StartWithAdminAsync()
    {
        var factory = new TestServerFactory(await postgres.CreateDatabaseAsync(), useRealBootstrap: true);
        using var client = factory.CreateClient();
        var code = (await File.ReadAllTextAsync(factory.SetupCodeFile, _ct)).Trim();
        var setup = await client.PostAsJsonAsync(ApiRoutes.Setup, new SetupRequest(code, "admin", _password), _ct);
        Assert.Equal(HttpStatusCode.NoContent, setup.StatusCode);
        return factory;
    }

    private static async Task<AdminWebClient> SignInAsync(TestServerFactory factory, string userName)
    {
        var client = new AdminWebClient(factory);
        using var _ = await client.LoginAsync(userName, _password);
        return client;
    }

    private static async Task<Guid> AddUserAsync(TestServerFactory factory, string name)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var hash = scope.ServiceProvider.GetRequiredService<IPasswordService>().Hash(_password);
        var user = User.Create(name, hash, UserRole.User, scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow());
        Assert.True(await scope.ServiceProvider.GetRequiredService<IUserRepository>().TryAddAsync(user, _ct));
        return user.Id;
    }

    private static async Task RecordNtfyErrorAsync(TestServerFactory factory, Guid userId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<INtfySettingsStore>();
        var now = scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow();
        await store.UpsertAsync(NtfySettings.Create(userId, null, "huskety-test", hideTitle: false, now), keepToken: false, _ct);
        await store.RecordErrorAsync(userId, "https://huskety.app/problems/ntfy-unreachable", _ct);
    }

    private static async Task RunMaintenanceAsync(TestServerFactory factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ISyncMaintenanceUseCase>().RunAsync(_ct);
    }

    private static string Cell(string html, string name)
    {
        var start = html.IndexOf($"data-status=\"{name}\">", StringComparison.Ordinal);
        Assert.True(start >= 0, $"Zeile {name} fehlt.");
        var from = html.IndexOf('>', start) + 1;
        return html[from..html.IndexOf("</td>", from, StringComparison.Ordinal)].Trim();
    }

    [Fact]
    public async Task Status_Admin_ZeigtVersionKontenGroesseUndNochKeinenAufraeumlauf()
    {
        await using var factory = await StartWithAdminAsync();
        await AddUserAsync(factory, "anna");
        using var admin = await SignInAsync(factory, "admin");

        var html = await admin.GetHtmlAsync("/admin/status");

        Assert.Equal(ServerInfo.ServerVersion, Cell(html, "version"));
        Assert.Equal("2", Cell(html, "accounts"));
        Assert.EndsWith(" MB", Cell(html, "database-size"), StringComparison.Ordinal);
        Assert.Equal("Not run since the server started.", Cell(html, "maintenance"));
        Assert.Equal("0", Cell(html, "ntfy-errors"));
        Assert.DoesNotContain("<script", html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Status_NachAufraeumlaufUndNtfyFehler_ZeigtErgebnisUndZahl()
    {
        await using var factory = await StartWithAdminAsync();
        await RecordNtfyErrorAsync(factory, await AddUserAsync(factory, "anna"));
        await AddUserAsync(factory, "bert");
        using var admin = await SignInAsync(factory, "admin");

        await RunMaintenanceAsync(factory);
        var html = await admin.GetHtmlAsync("/admin/status");

        Assert.EndsWith("UTC, succeeded", Cell(html, "maintenance"), StringComparison.Ordinal);
        Assert.Equal("1", Cell(html, "ntfy-errors"));
        Assert.Equal("3", Cell(html, "accounts"));
        Assert.DoesNotContain("ntfy-unreachable", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Status_OhneAnmeldung_LeitetAufLoginUm()
    {
        await using var factory = await StartWithAdminAsync();
        using var anonymous = new AdminWebClient(factory);

        using var response = await anonymous.GetAsync("/admin/status");

        Assert.True(AdminWebClient.IsRedirectTo(response, "/admin/login"));
    }

    [Fact]
    public async Task Status_NutzerOhneAdminRolle_LeitetAufLoginUm()
    {
        await using var factory = await StartWithAdminAsync();
        await AddUserAsync(factory, "anna");
        using var user = await SignInAsync(factory, "anna");

        using var response = await user.GetAsync("/admin/status");

        Assert.True(AdminWebClient.IsRedirectTo(response, "/admin/login"));
    }
}
