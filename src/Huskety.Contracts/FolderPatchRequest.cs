namespace Huskety.Contracts;

/// <summary>JSON Merge Patch (<c>application/merge-patch+json</c>): nur gesendete Felder werden geaendert, <c>null</c> leert ein Feld.</summary>
public sealed record FolderPatchRequest(string? Name, long? SortOrder);
