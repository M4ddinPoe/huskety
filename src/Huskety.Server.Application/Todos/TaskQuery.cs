namespace Huskety.Server.Application.Todos;

/// <summary>Abfrage der Aufgabenliste, wie sie in der Adresse steht.</summary>
/// <param name="List">Id einer Liste oder <c>inbox</c>.</param>
/// <param name="Due"><c>today</c> (heute faellig und ueberfaellig, nur offene) oder <c>overdue</c>.</param>
/// <param name="Cursor">Cursor der vorigen Seite.</param>
/// <param name="Limit">Eintraege je Seite, Standard 100, hoechstens 500.</param>
public sealed record TaskQuery(string? List, string? Due, string? Cursor, int? Limit);
