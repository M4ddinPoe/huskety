namespace Huskety.Contracts;

public sealed record FolderResponse(Guid Id, string Name, long SortOrder, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);
