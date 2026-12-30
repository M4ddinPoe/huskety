using Huskety.Contracts;

namespace Huskety.Server.Application.Scan;

/// <summary>Ergebnis eines Scans: Vorschlaege oder ein Fehler.</summary>
/// <param name="RetryAfter">Wartezeit bis zum naechsten freien Scan, nur bei <see cref="ScanFailure.LimitReached"/>.</param>
public sealed record ScanResult(ScanResponse? Response, ScanFailure Failure, TimeSpan? RetryAfter = null)
{
    public static ScanResult Of(ScanResponse response) => new(response, ScanFailure.None);

    public static ScanResult Failed(ScanFailure failure, TimeSpan? retryAfter = null) => new(null, failure, retryAfter);
}
