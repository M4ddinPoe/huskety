using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Huskety.Contracts;

namespace Huskety.Server.Tests.Api;

/// <summary>Die OpenAPI-Beschreibung entsteht aus dem Code und liegt zusaetzlich unter <c>docs/openapi/v1.json</c> im Repo.</summary>
public sealed class OpenApiTests
{
    private const string _updateVariable = "HUSKETY_UPDATE_OPENAPI";
    private static readonly CancellationToken _ct = TestContext.Current.CancellationToken;
    private static readonly JsonSerializerOptions _pretty = new() { WriteIndented = true };

    private static async Task<JsonNode> ServedAsync()
    {
        await using var factory = new TestServerFactory("Host=localhost;Database=unused");
        using var client = factory.CreateClient();
        var response = await client.GetAsync(ApiRoutes.OpenApi, _ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return JsonNode.Parse(await response.Content.ReadAsStringAsync(_ct))!;
    }

    private static string RepoFile()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Directory.Packages.props")))
        {
            directory = directory.Parent;
        }

        return Path.Combine(directory?.FullName ?? throw new InvalidOperationException("Repo root not found."), "docs", "openapi", "v1.json");
    }

    [Fact]
    public async Task Get_OhneAnmeldung_LiefertDieBeschreibungDieMitDerDateiImRepoUebereinstimmt()
    {
        var served = await ServedAsync();
        var path = RepoFile();
        if (Environment.GetEnvironmentVariable(_updateVariable) == "1")
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllTextAsync(path, served.ToJsonString(_pretty) + "\n", _ct);
        }

        Assert.True(File.Exists(path), $"docs/openapi/v1.json is missing. Generate it with {_updateVariable}=1 and commit the file.");
        var stored = JsonNode.Parse(await File.ReadAllTextAsync(path, _ct));

        Assert.True(
            JsonNode.DeepEquals(served, stored),
            $"docs/openapi/v1.json is out of date. Regenerate it with {_updateVariable}=1 and commit the file.");
    }

    [Fact]
    public async Task Beschreibung_AlleAdressenTragenDieVersionsnummer()
    {
        var served = await ServedAsync();

        var paths = served["paths"]!.AsObject().Select(pair => pair.Key).ToList();

        Assert.NotEmpty(paths);
        Assert.All(paths, path => Assert.StartsWith("/api/v1/", path, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Beschreibung_VerlangtAnmeldungAusserBeiOeffentlichenAdressen()
    {
        var served = await ServedAsync();

        Assert.Single(served["security"]!.AsArray());
        Assert.Empty(served["paths"]![ApiRoutes.Login]!["post"]!["security"]![0]!.AsObject());
        Assert.Empty(served["paths"]![ApiRoutes.Info]!["get"]!["security"]![0]!.AsObject());
        Assert.Null(served["paths"]![ApiRoutes.Folders]!["get"]!["security"]);
    }

    [Theory]
    [InlineData("/api/v1/folders", "get,post")]
    [InlineData("/api/v1/folders/{id}", "get,patch,delete")]
    [InlineData("/api/v1/lists", "get,post")]
    [InlineData("/api/v1/lists/{id}", "get,patch,delete")]
    [InlineData("/api/v1/tasks", "get,post")]
    [InlineData("/api/v1/tasks/{id}", "get,patch,delete")]
    [InlineData("/api/v1/folders/{id}/restore", "post")]
    [InlineData("/api/v1/lists/{id}/restore", "post")]
    [InlineData("/api/v1/tasks/{id}/restore", "post")]
    [InlineData("/api/v1/account", "get,patch")]
    [InlineData("/api/v1/account/ntfy", "get,put,delete")]
    [InlineData("/api/v1/account/ntfy/test", "post")]
    [InlineData("/api/v1/account/ai", "get,put,delete")]
    [InlineData("/api/v1/account/ai/test", "post")]
    [InlineData("/api/v1/auth/tokens", "get,post")]
    [InlineData("/api/v1/auth/tokens/{id}", "delete")]
    [InlineData("/api/v1/sync/push", "post")]
    [InlineData("/api/v1/sync/pull", "get")]
    [InlineData("/api/v1/events", "get")]
    [InlineData("/api/v1/scan", "post")]
    [InlineData("/api/v1/export", "get")]
    [InlineData("/api/v1/import", "post")]
    public async Task Beschreibung_EnthaeltDieVorgesehenenOperationen(string path, string methods)
    {
        var served = await ServedAsync();

        var operations = served["paths"]![path]!.AsObject().Select(pair => pair.Key).Order().ToArray();

        Assert.Equal(methods.Split(',').Order().ToArray(), operations);
    }
}
