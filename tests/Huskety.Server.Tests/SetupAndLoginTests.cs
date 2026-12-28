using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Huskety.Contracts;
using Npgsql;

namespace Huskety.Server.Tests;

/// <summary>Startet den Server gegen echtes PostgreSQL, richtet ihn ein und meldet sich an.</summary>
[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class SetupAndLoginTests(PostgresFixture postgres)
{
    private const string _password = "ein-langes-passwort";

    private async Task<(TestServerFactory Factory, string CodeFile, string Database)> StartAsync()
    {
        var database = await postgres.CreateDatabaseAsync();
        var factory = new TestServerFactory(database, useRealBootstrap: true);
        return (factory, factory.SetupCodeFile, database);
    }

    private static string SetupCodeFrom(string codeFile) => File.ReadAllText(codeFile).Trim();

    private static Task<HttpResponseMessage> SetupAsync(HttpClient client, string code, string password = _password) =>
        client.PostAsJsonAsync(ApiRoutes.Setup, new SetupRequest(code, "Admin", password), TestContext.Current.CancellationToken);

    [Fact]
    public async Task Setup_MitCodeAusDemLog_LegtAdminAnUndLoginFunktioniert()
    {
        var (factory, codeFile, database) = await StartAsync();
        await using var _ = factory;
        using var client = factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;

        var before = await client.GetFromJsonAsync<SetupStatusResponse>(ApiRoutes.SetupStatus, ct);
        var setup = await SetupAsync(client, SetupCodeFrom(codeFile).ToLowerInvariant());
        var after = await client.GetFromJsonAsync<SetupStatusResponse>(ApiRoutes.SetupStatus, ct);
        var login = await client.PostAsJsonAsync(ApiRoutes.Login, new LoginRequest("admin", _password), ct);

        Assert.True(before?.AdminRequired);
        Assert.Equal(HttpStatusCode.NoContent, setup.StatusCode);
        Assert.False(after?.AdminRequired);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var body = await login.Content.ReadFromJsonAsync<LoginResponse>(ct);
        Assert.False(string.IsNullOrEmpty(body?.Token));
        Assert.Equal(await StoredTokenHashAsync(database), Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(body.Token))));
    }

    [Fact]
    public async Task Start_OhneAdmin_SchreibtEinrichtungscodeNichtImLog()
    {
        var database = await postgres.CreateDatabaseAsync();
        var log = new CapturingLoggerProvider();
        await using var factory = new TestServerFactory(database, useRealBootstrap: true, log);
        using var client = factory.CreateClient();

        var code = SetupCodeFrom(factory.SetupCodeFile);

        Assert.NotEmpty(log.Messages);
        Assert.DoesNotContain(log.Messages, message => message.Contains(code, StringComparison.OrdinalIgnoreCase));
        Assert.Contains(log.Messages, message => Regex.IsMatch(message, @"bis \d{2}:\d{2} UTC"));
    }

    [Fact]
    public async Task Setup_NachEinrichtung_LiefertConflictMitProblemType()
    {
        var (factory, codeFile, _) = await StartAsync();
        await using var _ = factory;
        using var client = factory.CreateClient();
        await SetupAsync(client, SetupCodeFrom(codeFile));

        var second = await SetupAsync(client, SetupCodeFrom(codeFile));

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        var problem = await second.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Contains(ProblemTypes.SetupCompleted, problem, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Setup_MitFalschemCode_WirdAbgewiesenUndNachFuenfVersuchenGesperrt()
    {
        var (factory, codeFile, _) = await StartAsync();
        await using var _ = factory;
        using var client = factory.CreateClient();

        for (var attempt = 0; attempt < 5; attempt++)
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await SetupAsync(client, "AAAA-AAAA-AAAA")).StatusCode);
        }

        var locked = await SetupAsync(client, SetupCodeFrom(codeFile));
        Assert.Equal(HttpStatusCode.TooManyRequests, locked.StatusCode);
        Assert.Equal(TimeSpan.FromMinutes(15), locked.Headers.RetryAfter?.Delta);
    }

    [Fact]
    public async Task Setup_MitZuKurzemPasswort_LiefertValidierungsfehler()
    {
        var (factory, codeFile, _) = await StartAsync();
        await using var _ = factory;
        using var client = factory.CreateClient();

        var response = await SetupAsync(client, SetupCodeFrom(codeFile), "kurz");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_MitFalschemPasswort_LiefertUnauthorized()
    {
        var (factory, codeFile, _) = await StartAsync();
        await using var _ = factory;
        using var client = factory.CreateClient();
        await SetupAsync(client, SetupCodeFrom(codeFile));

        var login = await client.PostAsJsonAsync(
            ApiRoutes.Login, new LoginRequest("admin", "falsches-passwort"), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
    }

    [Fact]
    public async Task Login_NachFuenfFehlversuchen_IstAuchMitRichtigemPasswortGesperrt()
    {
        var (factory, codeFile, _) = await StartAsync();
        await using var _ = factory;
        using var client = factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;
        await SetupAsync(client, SetupCodeFrom(codeFile));
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var failed = await client.PostAsJsonAsync(ApiRoutes.Login, new LoginRequest("admin", "falsches-passwort"), ct);
            Assert.Equal(HttpStatusCode.Unauthorized, failed.StatusCode);
        }

        var locked = await client.PostAsJsonAsync(ApiRoutes.Login, new LoginRequest(" ADMIN ", _password), ct);

        Assert.Equal(HttpStatusCode.TooManyRequests, locked.StatusCode);
        Assert.NotNull(locked.Headers.RetryAfter?.Delta);
        Assert.Contains(ProblemTypes.LoginLocked, await locked.Content.ReadAsStringAsync(ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Start_ZweiServerGleichzeitigAufDerselbenDatenbank_MigrierenOhneFehler()
    {
        var database = await postgres.CreateDatabaseAsync();
        await using var first = new TestServerFactory(database, useRealBootstrap: true);
        await using var second = new TestServerFactory(database, useRealBootstrap: true);

        var responses = await Task.WhenAll(
            Task.Run(() => first.CreateClient().GetAsync(ApiRoutes.SetupStatus, TestContext.Current.CancellationToken)),
            Task.Run(() => second.CreateClient().GetAsync(ApiRoutes.SetupStatus, TestContext.Current.CancellationToken)));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
    }

    private static async Task<string?> StoredTokenHashAsync(string connectionString)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("SELECT \"TokenHash\" FROM sessions", connection);
        return (string?)await command.ExecuteScalarAsync();
    }
}
