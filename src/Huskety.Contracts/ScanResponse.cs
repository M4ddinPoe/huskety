namespace Huskety.Contracts;

/// <summary>Aufgabenvorschlaege aus einem Foto eines Zettels. Gespeichert wird nichts, die App zeigt sie zur Pruefung.</summary>
/// <param name="Items">Hoechstens 50 Vorschlaege in der Reihenfolge des Zettels.</param>
public sealed record ScanResponse(IReadOnlyList<ScanItem> Items);
