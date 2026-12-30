namespace Huskety.Server.Application.Scan;

/// <summary>Begrenzt die Scans je Konto (docs/festlegungen.md, "Scan-Grenze").</summary>
public interface IScanThrottle
{
    /// <summary>Zaehlt einen Scan, wenn das Konto noch darf. Sonst die Wartezeit bis zum naechsten freien Scan.</summary>
    TimeSpan? TryEnter(Guid userId);
}
