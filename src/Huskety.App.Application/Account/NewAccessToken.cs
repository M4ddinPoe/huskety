namespace Huskety.App.Application.Account;

/// <summary>Ergebnis des Erstellens eines Zugriffstokens.</summary>
/// <param name="Result">Ob das Token erstellt wurde.</param>
/// <param name="Token">Das Token im Klartext. Nur hier verfuegbar, der Server zeigt es kein zweites Mal.</param>
public sealed record NewAccessToken(AccountActionResult Result, string? Token);
