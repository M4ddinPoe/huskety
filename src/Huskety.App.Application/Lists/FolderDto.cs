namespace Huskety.App.Application.Lists;

/// <summary>Ein sichtbarer Ordner fuer die Oberflaeche. <paramref name="IsCollapsed"/> ist zugeklappt.</summary>
public sealed record FolderDto(Guid Id, string Name, bool IsCollapsed);
