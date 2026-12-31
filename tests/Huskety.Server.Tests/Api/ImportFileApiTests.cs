using System.Net;
using System.Text.Json.Nodes;
using Huskety.Contracts;
using Huskety.Contracts.Export;
using static Huskety.Server.Tests.Api.ImportClientExtensions;

namespace Huskety.Server.Tests.Api;

/// <summary>POST /api/v1/import mit Dateien, die kein gueltiger Export sind: abgelehnt mit stabilem Problem-Type, gespeichert wird nichts.</summary>
[Collection(PostgresGroup.Name)]
[Trait("Category", "Integration")]
public sealed class ImportFileApiTests(PostgresFixture postgres)
{
    [Theory]
    [InlineData("kaputt")]
    [InlineData("ohneTitel")]
    [InlineData("titelNull")]
    [InlineData("titelZuLang")]
    [InlineData("notizZuLang")]
    [InlineData("doppelteId")]
    [InlineData("keineUuidV7")]
    [InlineData("ohneEingang")]
    [InlineData("zweiEingaenge")]
    [InlineData("unbekanntesFeld")]
    [InlineData("unbekannteSortierung")]
    [InlineData("falschesDatum")]
    [InlineData("aufgabeNull")]
    [InlineData("falschesFormat")]
    [InlineData("versionAlsText")]
    public async Task Import_UngueltigeDatei_LiefertImportInvalidUndSpeichertNichts(string fall)
    {
        await using var server = await ApiTestServer.StartAsync(postgres);

        var response = await server.Anna.ImportRawAsync(Broken(fall));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ProblemTypes.ImportInvalid, await response.ProblemTypeAsync());
        await AssertNothingSavedAsync(server.Anna);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(0)]
    public async Task Import_UnbekannteVersion_LiefertImportVersion(int version)
    {
        await using var server = await ApiTestServer.StartAsync(postgres);
        var file = JsonNode.Parse(Valid())!;
        file["formatVersion"] = version;

        var response = await server.Anna.ImportRawAsync(file.ToJsonString());

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal(ProblemTypes.ImportVersion, await response.ProblemTypeAsync());
        await AssertNothingSavedAsync(server.Anna);
    }

    [Fact]
    public async Task Import_GroesserAls20MB_LiefertImportTooLarge()
    {
        await using var server = await ApiTestServer.StartAsync(postgres);

        var response = await server.Anna.ImportRawAsync(Valid() + new string(' ', ExportFormat.MaxImportBytes));

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        Assert.Equal(ProblemTypes.ImportTooLarge, await response.ProblemTypeAsync());
        await AssertNothingSavedAsync(server.Anna);
    }

    [Theory]
    [InlineData("text/plain")]
    [InlineData("application/merge-patch+json")]
    public async Task Import_KeinPlainJson_LiefertUnsupportedMediaType(string mediaType)
    {
        await using var server = await ApiTestServer.StartAsync(postgres);

        var response = await server.Anna.ImportRawAsync(Valid(), mediaType);

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
        await AssertNothingSavedAsync(server.Anna);
    }

    /// <summary>Gueltig: ein Ordner, eine Liste, zwei Aufgaben. Die erste Aufgabe bleibt in jedem Fall gueltig.</summary>
    private static string Valid() => ToJson(FileWith(
        Guid.CreateVersion7(),
        [FolderEntry(Guid.CreateVersion7(), "Privat")],
        [ListEntry(Guid.CreateVersion7(), "Einkauf")],
        [TaskEntry(Guid.CreateVersion7(), Guid.CreateVersion7(), "Gueltig"), TaskEntry(Guid.CreateVersion7(), Guid.CreateVersion7(), "Zweite")]));

    private static string Broken(string fall)
    {
        if (fall == "kaputt")
        {
            return Valid()[..^5];
        }

        var file = JsonNode.Parse(Valid())!.AsObject();
        var lists = file["lists"]!.AsArray();
        var tasks = file["tasks"]!.AsArray();
        var second = tasks[1]!.AsObject();
        Action change = fall switch
        {
            "ohneTitel" => () => second.Remove("title"),
            "titelNull" => () => second["title"] = null,
            "titelZuLang" => () => second["title"] = new string('x', 501),
            "notizZuLang" => () => second["note"] = new string('x', 20_001),
            "doppelteId" => () => second["id"] = file["folders"]![0]!["id"]!.GetValue<string>(),
            "keineUuidV7" => () => second["id"] = Guid.NewGuid().ToString(),
            "ohneEingang" => () => lists.RemoveAt(0),
            "zweiEingaenge" => () => lists[1]!["isInbox"] = true,
            "unbekanntesFeld" => () => second["priority"] = 1,
            "unbekannteSortierung" => () => lists[1]!["sortMode"] = "alphabet",
            "falschesDatum" => () => second["dueDate"] = "24.12.2026",
            "aufgabeNull" => () => tasks[1] = null,
            "falschesFormat" => () => file["format"] = "wunderlist-export",
            "versionAlsText" => () => file["formatVersion"] = "1",
            _ => throw new ArgumentOutOfRangeException(nameof(fall)),
        };
        change();
        return file.ToJsonString();
    }

    private static async Task AssertNothingSavedAsync(HttpClient client)
    {
        var export = await client.ExportAsync();
        Assert.Empty(export.Folders);
        Assert.True(Assert.Single(export.Lists).IsInbox);
        Assert.Empty(export.Tasks);
    }
}
