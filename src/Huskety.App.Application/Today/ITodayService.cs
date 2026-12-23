namespace Huskety.App.Application.Today;

/// <summary>Die Ansicht "Heute": alles Offene, das heute faellig oder schon ueberfaellig ist, aus allen Listen.</summary>
public interface ITodayService
{
    /// <summary>
    /// Offene Aufgaben mit Faelligkeitstag bis einschliesslich heute (lokaler Kalendertag des Geraets), geloeschte Aufgaben
    /// und Aufgaben geloeschter Listen ausgenommen. Ueberfaellige stehen zuerst, danach nach Faelligkeit und Uhrzeit.
    /// </summary>
    Task<IReadOnlyList<TodayTaskDto>> GetTodayAsync(CancellationToken cancellationToken);
}
