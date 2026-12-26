namespace Huskety.App.Application.Account;

/// <summary>Ein persoenliches Zugriffstoken des Kontos, ohne das Token selbst.</summary>
/// <param name="Id">ID des Tokens.</param>
/// <param name="Name">Name der Anbindung.</param>
/// <param name="CanWrite"><c>false</c> bei Tokens mit dem Recht "Lesen".</param>
/// <param name="CreatedAt">Erstellung in UTC.</param>
/// <param name="LastUsedAt">Letzte Nutzung in UTC, <c>null</c> solange nie benutzt.</param>
/// <param name="ExpiresAt">Ablauf in UTC, <c>null</c> ohne Ablauf.</param>
public sealed record AccessTokenDto(
    Guid Id, string Name, bool CanWrite, DateTimeOffset CreatedAt, DateTimeOffset? LastUsedAt, DateTimeOffset? ExpiresAt);
