namespace Huskety.Contracts;

/// <summary>Neues persoenliches Zugriffstoken per POST /api/v1/auth/tokens.</summary>
/// <param name="Name">Name der Anbindung, 1 bis 100 Zeichen.</param>
/// <param name="Access"><c>read</c> oder <c>readWrite</c>; ohne Angabe <c>read</c>.</param>
/// <param name="ExpiresAt">Ablauf in UTC, muss in der Zukunft liegen; ohne Angabe laeuft das Token nie ab.</param>
public sealed record CreateAccessTokenRequest(string? Name, string? Access = null, DateTimeOffset? ExpiresAt = null);
