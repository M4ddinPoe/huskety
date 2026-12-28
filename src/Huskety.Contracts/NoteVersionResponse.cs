namespace Huskety.Contracts;

/// <summary>Eine aufgehobene Fassung der Notiz einer Aufgabe. Der Server hebt sie 30 Tage auf (<c>ExpiresAt</c>).</summary>
/// <param name="Id">Kennung der Fassung, fuer das Wiederherstellen.</param>
/// <param name="Text">Der Text der Notiz.</param>
/// <param name="ChangedAt">Wann diese Fassung geschrieben wurde.</param>
/// <param name="DeviceId">Das Geraet oder die Sitzung, das sie geschrieben hat.</param>
/// <param name="DeviceName">Name der Sitzung, falls es sie noch gibt.</param>
/// <param name="ExpiresAt">Bis wann der Server die Fassung aufhebt.</param>
public sealed record NoteVersionResponse(
    Guid Id,
    string Text,
    DateTimeOffset ChangedAt,
    string DeviceId,
    string? DeviceName,
    DateTimeOffset ExpiresAt);
