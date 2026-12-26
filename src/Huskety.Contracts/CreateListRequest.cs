namespace Huskety.Contracts;

/// <summary>
/// Neue Liste. Ohne <c>Id</c> erzeugt der Server eine UUIDv7, ohne <c>SortOrder</c> kommt sie ans Ende,
/// ohne <c>SortMode</c> gilt <c>manual</c>.
/// </summary>
public sealed record CreateListRequest(
    Guid? Id, string? Name, Guid? FolderId, string? Color, string? Icon, long? SortOrder, string? SortMode = null);
