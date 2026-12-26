namespace Huskety.Server.Application.Abstractions;

/// <summary>Filter fuer Aufgabenlisten. Alle gesetzten Bedingungen gelten zugleich.</summary>
/// <param name="ListId">Nur Aufgaben dieser Liste.</param>
/// <param name="InboxOnly">Nur Aufgaben ohne Liste (Eingang).</param>
/// <param name="DueOnOrBefore">Nur offene Aufgaben, die an diesem Tag oder frueher faellig sind.</param>
/// <param name="OverdueAt">Nur offene, ueberfaellige Aufgaben zu dieser lokalen Wanduhrzeit.</param>
public sealed record TaskFilter(Guid? ListId, bool InboxOnly, DateOnly? DueOnOrBefore, DateTime? OverdueAt)
{
    public static TaskFilter None { get; } = new(null, false, null, null);
}
