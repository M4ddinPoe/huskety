namespace Huskety.Contracts;

/// <summary>Ein Aufgabenvorschlag aus einem Scan.</summary>
/// <param name="Title">Titel in der Sprache des Zettels, hoechstens 200 Zeichen.</param>
/// <param name="DueDate">Faelligkeit als <c>YYYY-MM-DD</c> ohne Uhrzeit, leer, wenn auf dem Zettel kein Datum steht.</param>
public sealed record ScanItem(string Title, string? DueDate);
