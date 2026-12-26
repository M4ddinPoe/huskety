namespace Huskety.Contracts;

/// <summary>Neuer Ordner. Ohne <c>Id</c> erzeugt der Server eine UUIDv7, ohne <c>SortOrder</c> kommt er ans Ende.</summary>
public sealed record CreateFolderRequest(Guid? Id, string? Name, long? SortOrder);
