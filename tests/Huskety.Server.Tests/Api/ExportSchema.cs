using System.Text.Json.Nodes;
using Json.Schema;

namespace Huskety.Server.Tests.Api;

/// <summary>Prueft einen Export gegen <c>docs/export/v1.schema.json</c>, samt Formaten (<c>uuid</c>, <c>date-time</c>).</summary>
internal static class ExportSchema
{
    private static readonly Lazy<JsonSchema> _schema = new(() => JsonSchema.FromFile(RepoFile()));

    public static bool IsValid(JsonNode export) => Evaluate(export).IsValid;

    public static void AssertValid(JsonNode export)
    {
        var result = Evaluate(export);
        var errors = (result.Details ?? [])
            .Where(detail => detail.Errors is not null)
            .SelectMany(detail => detail.Errors!.Select(error => $"{detail.InstanceLocation}: {error.Value}"));

        Assert.True(result.IsValid, "Export does not match docs/export/v1.schema.json: " + string.Join("; ", errors));
    }

    private static EvaluationResults Evaluate(JsonNode export) =>
        _schema.Value.Evaluate(export, new EvaluationOptions { OutputFormat = OutputFormat.List, RequireFormatValidation = true });

    private static string RepoFile()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Directory.Packages.props")))
        {
            directory = directory.Parent;
        }

        return Path.Combine(
            directory?.FullName ?? throw new InvalidOperationException("Repo root not found."), "docs", "export", "v1.schema.json");
    }
}
