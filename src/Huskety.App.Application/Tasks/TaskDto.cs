namespace Huskety.App.Application.Tasks;

/// <summary>Eine Aufgabe fuer die Oberflaeche.</summary>
public sealed record TaskDto(Guid Id, string Title, bool Completed);
