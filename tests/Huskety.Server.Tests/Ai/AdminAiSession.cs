using System.Net.Http.Json;
using Huskety.Contracts;
using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Outbound;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Huskety.Server.Tests.Ai;

/// <summary>Server mit eingerichtetem und angemeldetem Admin fuer die Seite /admin/ki. Loopback ist fuer ausgehende Aufrufe frei.</summary>
internal sealed class AdminAiSession : IAsyncDisposable
{
    public const string Page = "/admin/ki";

    private const string _adminPassword = "ein-langes-passwort";

    private AdminAiSession(TestServerFactory factory, AdminWebClient admin)
    {
        Factory = factory;
        Admin = admin;
    }

    public TestServerFactory Factory { get; }

    public AdminWebClient Admin { get; }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static async Task<AdminAiSession> StartAsync(
        string connectionString, ILoggerProvider logs, TimeSpan? outboundTimeout = null)
    {
        var factory = new TestServerFactory(connectionString, useRealBootstrap: true, logs)
        {
            Settings = new Dictionary<string, string?> { ["HUSKETY_OUTBOUND_ALLOW"] = "127.0.0.1" },
            ExtraServices = outboundTimeout is { } timeout
                ? services => services.AddHttpClient(OutboundHttp.ClientName, client => client.Timeout = timeout)
                : null,
        };
        using var client = factory.CreateClient();
        var code = (await File.ReadAllTextAsync(factory.SetupCodeFile, Ct)).Trim();
        using var setup = await client.PostAsJsonAsync(ApiRoutes.Setup, new SetupRequest(code, "admin", _adminPassword), Ct);
        var admin = new AdminWebClient(factory);
        using var login = await admin.LoginAsync("admin", _adminPassword);
        return new AdminAiSession(factory, admin);
    }

    public async Task<string> SaveAsync(string baseUrl, string model, string key)
    {
        using var response = await Admin.PostAsync(Page, Page + "?handler=Save",
            ("BaseUrl", baseUrl), ("Model", model), ("NewKey", key), ("AllowOwnProviders", "true"));
        return await response.Content.ReadAsStringAsync(Ct);
    }

    public async Task<string> TestConnectionAsync()
    {
        using var response = await Admin.PostAsync(Page, Page + "?handler=Test");
        return await response.Content.ReadAsStringAsync(Ct);
    }

    public async Task<string?> StoredProtectedKeyAsync()
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        return (await scope.ServiceProvider.GetRequiredService<IAiSettingsStore>().FindAsync(Ct))?.ProtectedKey;
    }

    public async Task<bool> AnyStoredAsync()
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IAiSettingsStore>().FindAsync(Ct) is not null;
    }

    public async ValueTask DisposeAsync()
    {
        Admin.Dispose();
        await Factory.DisposeAsync();
    }
}
