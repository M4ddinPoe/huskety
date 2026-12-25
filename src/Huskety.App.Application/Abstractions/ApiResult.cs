namespace Huskety.App.Application.Abstractions;

/// <summary>Ergebnis eines Serveraufrufs.</summary>
/// <param name="Value">Antwort bei Erfolg.</param>
/// <param name="Failure">Art des Fehlers; <see cref="ApiFailure.None"/> bei Erfolg.</param>
/// <param name="RetryAfter">Wartezeit nach einer Sperre wegen Fehlversuchen.</param>
public sealed record ApiResult<T>(T? Value, ApiFailure Failure, TimeSpan? RetryAfter = null)
{
    public bool IsSuccess => Failure == ApiFailure.None;
}
