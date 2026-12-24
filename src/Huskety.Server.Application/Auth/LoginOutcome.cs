namespace Huskety.Server.Application.Auth;

/// <summary>Ausgang eines Anmeldeversuchs. Sind beide Werte null, stimmen Benutzername oder Passwort nicht.</summary>
/// <param name="Result">Token und Ablauf nach erfolgreicher Anmeldung.</param>
/// <param name="RetryAfter">Restliche Wartezeit, wenn das Konto nach Fehlversuchen gesperrt ist.</param>
public sealed record LoginOutcome(LoginResult? Result, TimeSpan? RetryAfter)
{
    public static LoginOutcome Rejected { get; } = new(null, null);

    public static LoginOutcome Success(LoginResult result) => new(result, null);

    public static LoginOutcome Locked(TimeSpan retryAfter) => new(null, retryAfter);
}
