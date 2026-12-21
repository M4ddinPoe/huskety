namespace Huskety.App.Application.Tasks;

/// <summary>Eine Aufgabe fuer die Oberflaeche. <paramref name="HasNote"/> ist wahr, wenn sie eine nicht leere Notiz hat.</summary>
public sealed record TaskDto(Guid Id, string Title, bool Completed, bool HasNote = false);
