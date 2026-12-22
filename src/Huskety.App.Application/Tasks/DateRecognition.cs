namespace Huskety.App.Application.Tasks;

/// <summary>Ergebnis der Datumserkennung im Titel: der bereinigte Titel, der erkannte Tag und die freiwillige Uhrzeit.</summary>
public sealed record DateRecognition(string Title, DateOnly Date, TimeOnly? Time);
