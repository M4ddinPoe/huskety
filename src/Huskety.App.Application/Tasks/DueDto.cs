namespace Huskety.App.Application.Tasks;

/// <summary>Die Faelligkeit einer Aufgabe: Tag, freiwillige Uhrzeit (beides Wanduhrzeit ohne Zeitzone) und ob sie ueberfaellig ist.</summary>
public sealed record DueDto(DateOnly? Date, TimeOnly? Time, bool IsOverdue);
