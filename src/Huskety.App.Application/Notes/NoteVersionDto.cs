namespace Huskety.App.Application.Notes;

/// <summary>Eine aufgehobene Fassung der Notiz. <paramref name="DeviceName"/> fehlt, wenn es die Sitzung nicht mehr gibt.</summary>
public sealed record NoteVersionDto(Guid Id, string Text, DateTimeOffset ChangedAt, string? DeviceName, DateTimeOffset ExpiresAt);
