namespace Huskety.Contracts.Export;

/// <summary>
/// Ein Export aller Daten eines Kontos (Format <see cref="ExportFormat.Name"/>, Version <see cref="ExportFormat.Version"/>).
/// Ohne Papierkorb, Loeschmarkierungen, Notizfassungen, Sitzungen, Tokens und Einstellungen. Zeitpunkte in UTC.
/// </summary>
public sealed record HusketyExport(
    string Format,
    int FormatVersion,
    DateTime ExportedAt,
    IReadOnlyList<ExportFolder> Folders,
    IReadOnlyList<ExportList> Lists,
    IReadOnlyList<ExportTask> Tasks);
