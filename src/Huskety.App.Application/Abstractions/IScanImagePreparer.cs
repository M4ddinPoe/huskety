namespace Huskety.App.Application.Abstractions;

/// <summary>
/// Bereitet ein Foto fuer den Scan vor: aufrecht gedreht, verkleinert und ohne Metadaten (kein Ort, kein Geraet).
/// Rechenintensiv, darum nicht auf dem UI-Thread aufrufen.
/// </summary>
public interface IScanImagePreparer
{
    /// <summary>Liefert ein neu kodiertes JPEG des Fotos.</summary>
    /// <exception cref="ScanImageException">Das Foto ist nicht lesbar oder das Ergebnis zu gross.</exception>
    byte[] Prepare(ReadOnlySpan<byte> photo);
}
