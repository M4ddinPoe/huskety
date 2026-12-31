namespace Huskety.Contracts.Export;

/// <summary>Ein Ordner im Export. Zeitpunkte in UTC.</summary>
public sealed record ExportFolder(Guid Id, string Name, long SortOrder, DateTime CreatedAt, DateTime UpdatedAt);
