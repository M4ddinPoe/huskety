namespace Huskety.App.Application.Abstractions;

/// <summary>Grund, aus dem ein Foto nicht fuer den Scan vorbereitet werden konnte.</summary>
public enum ScanImageError
{
    /// <summary>Das Foto ist leer, beschaedigt oder kein unterstuetztes Bildformat.</summary>
    Unreadable,

    /// <summary>Auch das verkleinerte JPEG ist 5 MB oder groesser.</summary>
    TooLarge,
}
