namespace Huskety.App.Application.Lists;

/// <summary>
/// Eine sichtbare Liste fuer die Oberflaeche. <paramref name="TaskCount"/> zaehlt nicht geloeschte Aufgaben,
/// <paramref name="FolderId"/> ist der Ordner (oder <c>null</c> auf der obersten Ebene).
/// </summary>
public sealed record ListDto(Guid Id, string Name, string Color, string Icon, int TaskCount, Guid? FolderId = null);
