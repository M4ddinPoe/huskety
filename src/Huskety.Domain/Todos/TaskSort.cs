namespace Huskety.Domain.Todos;

/// <summary>Wie die Aufgaben einer Liste angezeigt werden. Die eigene Reihenfolge (<c>SortOrder</c>) bleibt davon unberuehrt.</summary>
public enum TaskSort
{
    /// <summary>Eigene Reihenfolge, per Ziehen geordnet.</summary>
    Manual = 0,

    /// <summary>Aufsteigend nach Faelligkeit; Aufgaben ohne Datum folgen in eigener Reihenfolge.</summary>
    ByDate = 1,
}
