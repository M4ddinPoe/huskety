namespace Huskety.App.Application.Notes;

/// <summary>Die Fassungen einer Notiz, neueste zuerst; leer, wenn <see cref="Status"/> nicht <see cref="NoteVersionStatus.Ok"/> ist.</summary>
public sealed record NoteVersionList(NoteVersionStatus Status, IReadOnlyList<NoteVersionDto> Versions);
