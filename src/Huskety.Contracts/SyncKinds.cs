namespace Huskety.Contracts;

/// <summary>Eintragsarten und Zustaende des Abgleichs.</summary>
public static class SyncKinds
{
    public const string Folder = "folder";
    public const string List = "list";
    public const string Task = "task";

    /// <summary>Feld, das einen Eintrag endgueltig entfernt (<c>true</c>).</summary>
    public const string PurgedField = "purged";

    /// <summary>Feld fuer Loeschen (<c>true</c>) und Wiederherstellen (<c>false</c>).</summary>
    public const string DeletedField = "deleted";

    public const string Accepted = "accepted";
    public const string Rejected = "rejected";

    /// <summary>Hoechstzahl der Aenderungen je Push.</summary>
    public const int MaxPushChanges = 500;

    /// <summary>Wie weit ein Zeitstempel in der Zukunft liegen darf, bevor der Server ihn auf seine Zeit begrenzt.</summary>
    public static readonly TimeSpan MaxClockAhead = TimeSpan.FromMinutes(5);
}
