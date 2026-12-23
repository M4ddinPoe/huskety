namespace Huskety.App.Application.Trash;

/// <summary>Inhalt des Papierkorbs: einzeln geloeschte Aufgaben und geloeschte Listen.</summary>
public sealed record TrashDto(IReadOnlyList<TrashTaskDto> Tasks, IReadOnlyList<TrashListDto> Lists);
