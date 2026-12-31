namespace Huskety.App.Application.Abstractions;

/// <summary>Speichert einen Export ueber den Speichern-Dialog des Systems (US-701b). Aufrufe kommen vom UI-Thread.</summary>
public interface IExportFileSaver
{
    /// <summary>
    /// Oeffnet den Dialog mit <paramref name="fileName"/> als Vorschlag und schreibt <paramref name="content"/> in die gewaehlte Datei.
    /// <c>false</c>, wenn der Nutzer abbricht.
    /// </summary>
    /// <exception cref="IOException">Der Dialog ist nicht verfuegbar oder die Datei liess sich nicht schreiben.</exception>
    Task<bool> SaveAsync(string fileName, ReadOnlyMemory<byte> content, CancellationToken cancellationToken);
}
