namespace Huskety.App.Application.Lists;

/// <summary>
/// Eine sichtbare Liste fuer die Oberflaeche. <paramref name="TaskCount"/> zaehlt nicht geloeschte Aufgaben,
/// <paramref name="FolderId"/> ist der Ordner (oder <c>null</c> auf der obersten Ebene),
/// <paramref name="IsInbox"/> kennzeichnet den Eingang (feste Liste; die Oberflaeche zeigt dafuer den uebersetzten Namen).
/// </summary>
public sealed record ListDto(
    Guid Id, string Name, string Color, string Icon, int TaskCount, Guid? FolderId = null, bool IsInbox = false);
