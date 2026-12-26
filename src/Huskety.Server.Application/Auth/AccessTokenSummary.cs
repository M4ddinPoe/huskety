using Huskety.Domain.Accounts;

namespace Huskety.Server.Application.Auth;

/// <summary>Angezeigte Angaben eines Zugriffstokens, ohne das Token selbst.</summary>
public sealed record AccessTokenSummary(
    Guid Id, string Name, AccessRight Right, DateTimeOffset CreatedAt, DateTimeOffset? LastUsedAt, DateTimeOffset? ExpiresAt);
