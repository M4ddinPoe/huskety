using System.Net.Http.Headers;
using System.Net.Http.Json;
using Huskety.Contracts;
using Huskety.Domain.Accounts;
using Huskety.Server.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Huskety.Server.Tests.Api;

/// <summary>Ein Server gegen echtes PostgreSQL mit zwei angemeldeten Nutzern, Anna und Bert.</summary>
internal sealed class ApiTestServer : IAsyncDisposable
{
    private const string _password = "ein-langes-passwort";

    private readonly TestServerFactory _factory;

    private ApiTestServer(TestServerFactory factory, string connectionString, HttpClient anna, HttpClient bert)
    {
        _factory = factory;
        ConnectionString = connectionString;
        Anna = anna;
        Bert = bert;
    }

    public string ConnectionString { get; }

    public HttpClient Anna { get; }

    public HttpClient Bert { get; }

    public IServiceProvider Services => _factory.Services;

    public static async Task<ApiTestServer> StartAsync(PostgresFixture postgres, TimeProvider? clock = null) =>
        await StartOnAsync(await postgres.CreateDatabaseAsync(), clock);

    /// <summary>Startet einen Server mit weiteren Umgebungsvariablen (<see cref="TestServerFactory.Settings"/>).</summary>
    public static async Task<ApiTestServer> StartAsync(PostgresFixture postgres, IReadOnlyDictionary<string, string?> settings) =>
        await StartOnAsync(await postgres.CreateDatabaseAsync(), settings: settings);

    /// <summary>Startet einen Server auf einer vorhandenen Datenbank, etwa fuer einen Neustart; Anna und Bert melden sich neu an.</summary>
    public static async Task<ApiTestServer> StartOnAsync(
        string connectionString,
        TimeProvider? clock = null,
        IReadOnlyDictionary<string, string?>? settings = null,
        ILoggerProvider? logger = null)
    {
        var factory = new TestServerFactory(connectionString, useRealBootstrap: true, logger is null ? [] : [logger])
        {
            Clock = clock,
            Settings = settings ?? new Dictionary<string, string?>(),
        };
        using var anonymous = factory.CreateClient();
        await AddUsersAsync(factory, "anna", "bert");
        return new ApiTestServer(factory, connectionString, await SignInAsync(factory, "anna"), await SignInAsync(factory, "bert"));
    }

    public HttpClient Anonymous() => _factory.CreateClient();

    public async ValueTask DisposeAsync()
    {
        Anna.Dispose();
        Bert.Dispose();
        await _factory.DisposeAsync();
    }

    private static async Task AddUsersAsync(TestServerFactory factory, params string[] names)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        var hash = scope.ServiceProvider.GetRequiredService<IPasswordService>().Hash(_password);
        foreach (var name in names)
        {
            await users.TryAddAsync(User.Create(name, hash, UserRole.User, DateTimeOffset.UtcNow), TestContext.Current.CancellationToken);
        }
    }

    private static async Task<HttpClient> SignInAsync(TestServerFactory factory, string name)
    {
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync(
            ApiRoutes.Login, new LoginRequest(name, _password), TestContext.Current.CancellationToken);
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>(TestContext.Current.CancellationToken);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.Token);
        return client;
    }
}
