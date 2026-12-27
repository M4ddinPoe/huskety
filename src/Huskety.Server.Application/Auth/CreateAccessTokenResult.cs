namespace Huskety.Server.Application.Auth;

/// <summary>Ergebnis des Erstellens: das neue Token samt Klartext oder die Angabe, welches Feld ungueltig war.</summary>
/// <param name="Token">Klartext des Tokens, nur in dieser Antwort.</param>
/// <param name="Summary">Angaben zum neuen Token.</param>
/// <param name="InvalidField"><c>name</c> oder <c>expiresAt</c>, sonst <c>null</c>.</param>
public sealed record CreateAccessTokenResult(string? Token, AccessTokenSummary? Summary, string? InvalidField)
{
    public static CreateAccessTokenResult Invalid(string field) => new(null, null, field);
}
