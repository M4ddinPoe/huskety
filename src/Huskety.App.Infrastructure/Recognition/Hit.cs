namespace Huskety.App.Infrastructure.Recognition;

/// <summary>Ein erkannter Textabschnitt (Start und Laenge im Original) mit dem erkannten Wert.</summary>
internal sealed record Hit<T>(int Index, int Length, T Value);
