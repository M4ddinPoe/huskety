namespace Huskety.App.Application.Scan;

/// <summary>Ein Aufgabenvorschlag aus einem Scan; gespeichert wird er erst nach der Pruefung (US-604).</summary>
public sealed record ScanSuggestionDto(string Title, DateOnly? DueDate);
