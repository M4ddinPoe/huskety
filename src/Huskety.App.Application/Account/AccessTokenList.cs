namespace Huskety.App.Application.Account;

/// <summary>Liste der Zugriffstokens samt Ergebnis des Abrufs.</summary>
/// <param name="Result">Ob die Liste geladen werden konnte.</param>
/// <param name="Tokens">Die Tokens, leer wenn nicht geladen.</param>
public sealed record AccessTokenList(AccountActionResult Result, IReadOnlyList<AccessTokenDto> Tokens);
