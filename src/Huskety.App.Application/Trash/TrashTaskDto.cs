namespace Huskety.App.Application.Trash;

/// <summary>
/// Eine geloeschte Aufgabe. <paramref name="ListName"/> ist die Herkunftsliste; ist <paramref name="ListIsInbox"/> wahr
/// (oder die Liste ist endgueltig weg), kommt die Aufgabe in den Eingang zurueck und die Oberflaeche setzt dessen Namen ein.
/// </summary>
public sealed record TrashTaskDto(Guid Id, string Title, string ListName, bool ListIsInbox, DateTimeOffset DeletedAt);
