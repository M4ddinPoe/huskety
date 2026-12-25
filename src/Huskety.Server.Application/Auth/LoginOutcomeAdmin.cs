namespace Huskety.Server.Application.Auth;

/// <summary>Ausgang der Anmeldung an der Verwaltungsseite. Sind beide Werte null, wird die Anmeldung abgewiesen.</summary>
/// <param name="Identity">Das angemeldete Konto.</param>
/// <param name="RetryAfter">Restliche Wartezeit nach zu vielen Fehlversuchen.</param>
public sealed record LoginOutcomeAdmin(AccountIdentity? Identity, TimeSpan? RetryAfter);
