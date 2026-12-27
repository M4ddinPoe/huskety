namespace Huskety.Server.Application.Todos;

/// <summary>Ein Feld einer Aenderung: gesendet oder nicht. Gesendet mit <c>null</c> heisst: leeren.</summary>
internal readonly record struct Change<T>(bool Present, T Value);
