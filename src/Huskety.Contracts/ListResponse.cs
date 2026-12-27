namespace Huskety.Contracts;

/// <summary>Eine Liste. <c>SortMode</c> ist <c>manual</c> oder <c>due</c>.</summary>
public sealed record ListResponse(
    Guid Id,
    string Name,
    Guid? FolderId,
    string? Color,
    string? Icon,
    long SortOrder,
    string SortMode,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
