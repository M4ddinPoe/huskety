namespace Huskety.Contracts;

/// <summary>Antwort auf POST /api/v1/auth/tokens. Nur hier steht das Token im Klartext, spaeter nie wieder.</summary>
/// <param name="Token">Das Token, <c>hky_</c> und 32 Zeichen.</param>
/// <param name="Details">Die uebrigen Angaben wie in der Liste.</param>
public sealed record CreatedAccessTokenResponse(string Token, AccessTokenResponse Details);
