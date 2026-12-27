namespace Huskety.Contracts;

public sealed record ListResponse(
    Guid Id,
    string Name,
    Guid? FolderId,
    string? Color,
    string? Icon,
    long SortOrder,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
