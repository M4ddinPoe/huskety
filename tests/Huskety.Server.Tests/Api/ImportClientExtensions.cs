using System.Text;
using System.Text.Json;
using Huskety.Contracts;
using Huskety.Contracts.Export;

namespace Huskety.Server.Tests.Api;

/// <summary>Hilfen fuer POST /api/v1/import: Dateien von Hand bauen, senden und den Export zum Vergleich holen.</summary>
internal static class ImportClientExtensions
{
    private static readonly DateTime _at = new(2026, 12, 24, 11, 0, 0, DateTimeKind.Utc);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static Task<HttpResponseMessage> ImportRawAsync(this HttpClient client, string json, string mediaType = "application/json") =>
        client.PostAsync(ApiRoutes.Import, new StringContent(json, Encoding.UTF8, mediaType), Ct);

    public static async Task<ImportResponse> ImportAsync(this HttpClient client, string json) =>
        await client.ImportRawAsync(json).ReadAsync<ImportResponse>();

    public static async Task<string> ExportJsonAsync(this HttpClient client)
    {
        var response = await client.GetApiAsync(ApiRoutes.Export);
        Assert.True(response.IsSuccessStatusCode);
        return await response.Content.ReadAsStringAsync(Ct);
    }

    public static async Task<HusketyExport> ExportAsync(this HttpClient client) =>
        await client.GetApiAsync(ApiRoutes.Export).ReadAsync<HusketyExport>();

    public static string ToJson(HusketyExport file) => JsonSerializer.Serialize(file, JsonSerializerOptions.Web);

    /// <summary>Eine Datei mit eigenem Eingang (<paramref name="inboxId"/>) und den angegebenen Eintraegen.</summary>
    public static HusketyExport FileWith(
        Guid inboxId, IReadOnlyList<ExportFolder>? folders = null, IReadOnlyList<ExportList>? lists = null, IReadOnlyList<ExportTask>? tasks = null) =>
        new(
            ExportFormat.Name,
            ExportFormat.Version,
            _at,
            folders ?? [],
            [new ExportList(inboxId, "Inbox", true, null, null, null, "manual", 0, _at, _at), .. lists ?? []],
            tasks ?? []);

    public static ExportFolder FolderEntry(Guid id, string name) => new(id, name, 3, _at, _at);

    public static ExportList ListEntry(Guid id, string name, Guid? folderId = null) =>
        new(id, name, false, folderId, "green", "shopping-cart", "due", 5, _at, _at);

    public static ExportTask TaskEntry(Guid id, Guid listId, string title) =>
        new(id, listId, title, null, null, null, null, false, null, 7, _at, _at);
}
