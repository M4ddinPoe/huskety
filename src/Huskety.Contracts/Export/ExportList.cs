namespace Huskety.Contracts.Export;

/// <summary>
/// Eine Liste im Export. Genau eine Liste traegt <c>IsInbox</c>: der Eingang. <c>FolderId</c> verweist auf einen Ordner
/// desselben Exports oder ist leer. Farbe als Schluessel, Symbol als Lucide-Name. Zeitpunkte in UTC.
/// </summary>
public sealed record ExportList(
    Guid Id,
    string Name,
    bool IsInbox,
    Guid? FolderId,
    string? Color,
    string? Icon,
    string SortMode,
    long SortOrder,
    DateTime CreatedAt,
    DateTime UpdatedAt);
