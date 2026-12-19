using System.Text.Json;
using System.Text.Json.Nodes;

namespace Huskety.Poc.Handwriting;

/// <summary>
/// Liest appsettings.json und danach appsettings.Local.json (nicht im Repository).
/// Werte aus der lokalen Datei ueberschreiben die allgemeinen, so bleibt der Schluessel lokal.
/// </summary>
internal static class SettingsLoader
{
    public const string SharedFile = "appsettings.json";
    public const string LocalFile = "appsettings.Local.json";
    private const string Section = "Recognition";

    public static PocSettings Load(string directory)
    {
        var merged = new JsonObject();
        MergeSection(Path.Combine(directory, SharedFile), merged);
        MergeSection(Path.Combine(directory, LocalFile), merged);
        return Create(merged);
    }

    private static void MergeSection(string path, JsonObject target)
    {
        if (!File.Exists(path))
        {
            return;
        }

        JsonNode? root;
        try
        {
            root = JsonNode.Parse(File.ReadAllText(path));
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException($"{Path.GetFileName(path)} ist kein gueltiges JSON: {ex.Message}", ex);
        }

        if (root?[Section] is not JsonObject section)
        {
            return;
        }

        foreach (var (key, value) in section)
        {
            target[key] = value?.DeepClone();
        }
    }

    private static PocSettings Create(JsonObject section)
    {
        var apiKey = ReadString(section, "ApiKey");
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException(
                $"'{Section}:ApiKey' fehlt. Lege {LocalFile} an (Vorlage: appsettings.Local.example.json).");
        }

        return new PocSettings(
            Endpoint: ReadEndpoint(section),
            Model: Require(section, "Model"),
            ApiKey: apiKey,
            Prompt: Require(section, "Prompt"),
            JsonMode: ReadBool(section, "JsonMode", fallback: true),
            PhotosDirectory: ReadString(section, "PhotosDirectory") ?? "photos",
            OutputDirectory: ReadString(section, "OutputDirectory") ?? "output");
    }

    private static Uri ReadEndpoint(JsonObject section)
    {
        var value = Require(section, "Endpoint");
        var withSlash = value.EndsWith('/') ? value : value + "/";
        if (!Uri.TryCreate(withSlash, UriKind.Absolute, out var uri) || uri.Scheme is not ("https" or "http"))
        {
            throw new InvalidOperationException($"'{Section}:Endpoint' ist keine gueltige http(s)-Adresse: {value}");
        }

        return uri;
    }

    private static string Require(JsonObject section, string key) =>
        ReadString(section, key) is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException($"'{Section}:{key}' fehlt in den AppSettings.");

    private static bool ReadBool(JsonObject section, string key, bool fallback) => section[key] switch
    {
        null => fallback,
        JsonValue value when value.TryGetValue<bool>(out var flag) => flag,
        _ => throw new InvalidOperationException($"'{Section}:{key}' muss true oder false sein."),
    };

    private static string? ReadString(JsonObject section, string key) =>
        section[key] is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;
}
