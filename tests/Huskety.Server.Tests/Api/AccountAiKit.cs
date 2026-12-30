using System.Text;
using Huskety.Contracts;
using Huskety.Domain.Ai;
using Huskety.Server.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.Server.Tests.Api;

/// <summary>Helfer fuer /api/v1/account/ai: eigenen Zugang speichern und den Zugang des Admins direkt hinterlegen.</summary>
internal static class AccountAiKit
{
    public const string Key = "sk-test-eigener-schluessel-4711";
    public const string AdminKey = "sk-test-admin-schluessel-0815";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static Task<HttpResponseMessage> PutAiAsync(this HttpClient client, string json) =>
        client.PutAsync(ApiRoutes.AccountAi, new StringContent(json, Encoding.UTF8, "application/json"), Ct);

    public static string OwnJson(string baseUrl, string? key = Key) =>
        key is null
            ? $$"""{"baseUrl":"{{baseUrl}}","model":"eigenes-modell"}"""
            : $$"""{"baseUrl":"{{baseUrl}}","model":"eigenes-modell","apiKey":"{{key}}"}""";

    public static async Task SaveAdminAiAsync(this ApiTestServer server, string baseUrl, bool allowOwn)
    {
        await using var scope = server.Services.CreateAsyncScope();
        var settings = AiSettings.Create(baseUrl, "mistral-small-latest", allowOwn, DateTimeOffset.UtcNow);
        settings.ChangeKey(scope.ServiceProvider.GetRequiredService<ISecretProtector>().Protect(AdminKey));
        await scope.ServiceProvider.GetRequiredService<IAiSettingsStore>().UpsertAsync(settings, keepKey: false, Ct);
    }
}
