using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Huskety.Contracts;
using Huskety.Server.Application.Reminders;
using Microsoft.Extensions.DependencyInjection;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace Huskety.Server.Tests.Api;

/// <summary>
/// ntfy-Ersatz (WireMock.Net auf 127.0.0.1, freigegeben per HUSKETY_OUTBOUND_ALLOW) und Helfer fuer Erinnerungen.
/// Die Uhr steht auf dem 24.12.2026, 12:00 UTC (13:00 in Berlin).
/// </summary>
internal sealed class ReminderTestKit : IDisposable
{
    public const string HiddenText = "Eine Aufgabe ist fällig";

    private readonly WireMockServer _ntfy = WireMockServer.Start();

    public AdvancingTimeProvider Clock { get; } = new();

    public IReadOnlyDictionary<string, string?> Settings { get; } =
        new Dictionary<string, string?> { ["HUSKETY_OUTBOUND_ALLOW"] = "127.0.0.1" };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private string NtfyUrl => $"http://127.0.0.1:{_ntfy.Port}";

    public void Dispose() => _ntfy.Stop();

    public void Answer(int status, TimeSpan? delay = null)
    {
        var response = Response.Create().WithStatusCode(status);
        _ntfy.ResetMappings();
        _ntfy.Given(Request.Create().WithPath("/").UsingPost()).RespondWith(delay is { } wait ? response.WithDelay(wait) : response);
    }

    public async Task<ApiTestServer> StartAsync(PostgresFixture postgres) =>
        await ApiTestServer.StartOnAsync(await postgres.CreateDatabaseAsync(), Clock, Settings);

    public Task<ApiTestServer> RestartAsync(ApiTestServer server) => ApiTestServer.StartOnAsync(server.ConnectionString, Clock, Settings);

    /// <summary>Zeitzone des Kontos und ntfy-Anbindung an den Ersatz mit dem Thema <paramref name="topic"/>.</summary>
    public async Task ConnectAsync(HttpClient user, string topic, string timeZone = "Europe/Berlin", bool hideTitle = false)
    {
        (await user.PatchJsonAsync(ApiRoutes.Account, $$"""{"timeZone":"{{timeZone}}"}""")).EnsureSuccessStatusCode();
        var json = $$"""{"serverUrl":"{{NtfyUrl}}","topic":"{{topic}}","hideTitle":{{(hideTitle ? "true" : "false")}}}""";
        (await user.PutAsync(ApiRoutes.AccountNtfy, new StringContent(json, Encoding.UTF8, "application/json"), Ct)).EnsureSuccessStatusCode();
    }

    public static async Task<TaskResponse> NewReminderAsync(
        HttpClient user, string title, string reminderAt, Guid? listId = null, bool completed = false) =>
        await (await user.PostAsJsonAsync(
            ApiRoutes.Tasks, new CreateTaskRequest(null, listId, title, null, null, null, reminderAt, completed, null), Ct))
            .ReadAsync<TaskResponse>();

    public static async Task RunAsync(ApiTestServer server)
    {
        await using var scope = server.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IReminderDeliveryUseCase>().RunAsync(HiddenText, Ct);
    }

    public static async Task<string?> LastErrorAsync(HttpClient user) =>
        (await user.GetApiAsync(ApiRoutes.AccountNtfy).ReadAsync<NtfySettingsResponse>()).LastError;

    /// <summary>Alle an ntfy gesendeten Nachrichten als (Thema, Titel, Text), in der Reihenfolge des Eingangs.</summary>
    public IReadOnlyList<(string Topic, string Title, string Message)> Sent() =>
        [.. _ntfy.LogEntries.Select(entry =>
        {
            using var body = JsonDocument.Parse(entry.RequestMessage!.Body!);
            var root = body.RootElement;
            return (root.GetProperty("topic").GetString()!, root.GetProperty("title").GetString()!, root.GetProperty("message").GetString()!);
        })];

    /// <summary>Feldnamen der ersten Nachricht, um zu pruefen, dass weder Link noch Notiz mitgehen.</summary>
    public IReadOnlyList<string> FieldsOfFirst()
    {
        using var body = JsonDocument.Parse(_ntfy.LogEntries[0].RequestMessage!.Body!);
        return [.. body.RootElement.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal)];
    }
}
