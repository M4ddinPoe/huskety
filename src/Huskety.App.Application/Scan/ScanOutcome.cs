namespace Huskety.App.Application.Scan;

/// <summary>Ergebnis eines Scans.</summary>
/// <param name="Status">Erfolg oder Grund des Fehlers.</param>
/// <param name="Suggestions">Die Vorschlaege in der Reihenfolge des Zettels; leer bei einem Fehler.</param>
/// <param name="RetryAfter">Bei <see cref="ScanStatus.LimitReached"/> die Wartezeit, falls der Server sie nennt.</param>
public sealed record ScanOutcome(ScanStatus Status, IReadOnlyList<ScanSuggestionDto> Suggestions, TimeSpan? RetryAfter = null)
{
    public static ScanOutcome Failure(ScanStatus status, TimeSpan? retryAfter = null) => new(status, [], retryAfter);
}
