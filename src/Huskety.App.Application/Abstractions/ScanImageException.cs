namespace Huskety.App.Application.Abstractions;

/// <summary>
/// Ein Foto liess sich nicht fuer den Scan vorbereiten. Die Oberflaeche uebersetzt anhand von <see cref="Error"/>,
/// nie anhand des Textes. Der Text enthaelt keine Bildinhalte.
/// </summary>
public sealed class ScanImageException : Exception
{
    public ScanImageException(ScanImageError error)
        : base(MessageFor(error))
    {
        Error = error;
    }

    public ScanImageException(ScanImageError error, Exception inner)
        : base(MessageFor(error), inner)
    {
        Error = error;
    }

    public ScanImageError Error { get; }

    private static string MessageFor(ScanImageError error) => error switch
    {
        ScanImageError.TooLarge => "The prepared photo is 5 MB or larger.",
        _ => "The photo could not be read.",
    };
}
