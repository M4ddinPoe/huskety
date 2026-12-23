namespace Huskety.App.Application.Trash;

/// <summary>Eine geloeschte Liste; <paramref name="TaskCount"/> zaehlt die mit ihr geloeschten Aufgaben.</summary>
public sealed record TrashListDto(Guid Id, string Name, int TaskCount, DateTimeOffset DeletedAt);
