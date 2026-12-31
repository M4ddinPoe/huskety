using System.Globalization;

namespace Huskety.Contracts.Export;

/// <summary>Kennung und Version des Exportformats, beschrieben in <c>docs/export/README.md</c> und <c>docs/export/v1.schema.json</c>.</summary>
public static class ExportFormat
{
    public const string Name = "huskety-export";

    public const int Version = 1;

    /// <summary>Groesste Exportdatei, die <c>POST /api/v1/import</c> annimmt: 20 MB.</summary>
    public const int MaxImportBytes = 20 * 1024 * 1024;

    /// <summary>Dateiname eines Exports vom angegebenen Tag: <c>huskety-export-JJJJ-MM-TT.json</c>.</summary>
    public static string FileName(DateOnly day) => $"{Name}-{day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}.json";
}
