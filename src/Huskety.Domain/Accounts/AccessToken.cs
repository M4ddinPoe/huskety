namespace Huskety.Domain.Accounts;

/// <summary>Persoenliches Zugriffstoken fuer eine Anbindung. Vom Token ist nur der Hash gespeichert.</summary>
public sealed class AccessToken
{
    public const int MaxNameLength = 100;

    private AccessToken()
    {
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string TokenHash { get; private set; } = string.Empty;

    public AccessRight Right { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? LastUsedAt { get; private set; }

    public DateTimeOffset? ExpiresAt { get; private set; }

    public bool CanWrite => Right == AccessRight.ReadWrite;

    public static AccessToken Create(
        Guid userId, string name, string tokenHash, AccessRight right, DateTimeOffset now, DateTimeOffset? expiresAt) => new()
        {
            Id = Guid.CreateVersion7(now),
            UserId = userId,
            Name = name.Trim(),
            TokenHash = tokenHash,
            Right = right,
            CreatedAt = now,
            ExpiresAt = expiresAt,
        };

    /// <summary>Ein Name ist gueltig, wenn er nach dem Trimmen nicht leer und hoechstens 100 Zeichen lang ist.</summary>
    public static bool IsValidName(string? name)
    {
        var length = name?.Trim().Length ?? 0;
        return length is > 0 and <= MaxNameLength;
    }

    public bool IsExpired(DateTimeOffset now) => ExpiresAt is { } expiresAt && expiresAt <= now;

    public void MarkUsed(DateTimeOffset now) => LastUsedAt = now;
}
