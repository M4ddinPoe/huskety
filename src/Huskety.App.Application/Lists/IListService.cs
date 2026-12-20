namespace Huskety.App.Application.Lists;

/// <summary>Use Cases zum Verwalten von Listen. Alles wird zuerst lokal gespeichert.</summary>
public interface IListService
{
    /// <summary>Sichtbare Listen in der vom Nutzer gewaehlten Reihenfolge.</summary>
    Task<IReadOnlyList<ListDto>> GetListsAsync(CancellationToken cancellationToken);

    /// <summary>Legt eine Liste ans Ende an, mit zufaelliger Farbe aus der Palette.</summary>
    Task<ListDto> CreateAsync(string name, CancellationToken cancellationToken);

    /// <summary>Aendert Name, Farbe (Hex) und Symbol; nur tatsaechlich geaenderte Felder werden gestempelt.</summary>
    Task UpdateAsync(Guid id, string name, string color, string icon, CancellationToken cancellationToken);

    /// <summary>
    /// Verschiebt die Liste an die Position <paramref name="newIndex"/> (0-basiert) unter den sichtbaren Listen
    /// derselben Gruppe (gleicher Ordner oder oberste Ebene).
    /// </summary>
    Task MoveAsync(Guid id, int newIndex, CancellationToken cancellationToken);

    /// <summary>Markiert die Liste und alle ihre Aufgaben als geloescht (Soft Delete).</summary>
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}
