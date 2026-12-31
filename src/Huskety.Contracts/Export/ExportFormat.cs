using System.Globalization;

namespace Huskety.Contracts.Export;

/// <summary>Kennung und Version des Exportformats, beschrieben in <c>docs/export/README.md</c> und <c>docs/export/v1.schema.json</c>.</summary>
public static class ExportFormat
{
    public const string Name = "huskety-export";

    public const int Version = 1;

    /// <summary>Dateiname eines Exports vom angegebenen Tag: <c>huskety-export-JJJJ-MM-TT.json</c>.</summary>
    public static string FileName(DateOnly day) => $"{Name}-{day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}.json";
}
