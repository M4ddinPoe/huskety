namespace Huskety.Contracts;

/// <summary>Ein persoenliches Zugriffstoken in GET /api/v1/auth/tokens. Das Token selbst ist nie enthalten.</summary>
/// <param name="Id">ID des Tokens, nicht das Token.</param>
/// <param name="Name">Name der Anbindung.</param>
/// <param name="Access"><c>read</c> oder <c>readWrite</c>.</param>
/// <param name="CreatedAt">Erstellung in UTC.</param>
/// <param name="LastUsedAt">Letzte Nutzung in UTC, <c>null</c> solange es nie benutzt wurde.</param>
/// <param name="ExpiresAt">Ablauf in UTC, <c>null</c> bei Tokens ohne Ablauf.</param>
public sealed record AccessTokenResponse(
    Guid Id, string Name, string Access, DateTimeOffset CreatedAt, DateTimeOffset? LastUsedAt, DateTimeOffset? ExpiresAt);
