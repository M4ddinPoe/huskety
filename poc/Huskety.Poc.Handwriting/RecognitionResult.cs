namespace Huskety.Poc.Handwriting;

/// <summary>Ergebnis fuer ein Foto, wird als &lt;foto&gt;.json im Ausgabeordner gespeichert.</summary>
internal sealed record RecognitionResult(string Photo, string Model, long DurationMs, IReadOnlyList<string> Lines);
