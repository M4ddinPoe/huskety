namespace Huskety.App.ViewModels.Scan;

/// <summary>Speichern der Pruefansicht: jede gewaehlte Aufgabe ueber die normalen Use Cases, zuerst lokal.</summary>
public sealed partial class ScanViewModel
{
    /// <summary>Legt die gewaehlten Vorschlaege der Reihe nach an; jeder gespeicherte verschwindet aus der Pruefansicht.</summary>
    private async Task<int> SaveChosenAsync(Guid listId)
    {
        var saved = 0;
        foreach (var item in Suggestions.Where(item => item.IsChosen).ToList())
        {
            if (!await TrySaveAsync(listId, item))
            {
                break;
            }

            Remove(item);
            saved++;
        }

        return saved;
    }

    /// <summary>Gelingt das Datum nicht, wird die gerade angelegte Aufgabe wieder geloescht, damit kein halber Stand bleibt.</summary>
    private async Task<bool> TrySaveAsync(Guid listId, ScanSuggestionItemViewModel item)
    {
        Guid? created = null;
        try
        {
            var task = await tasks.AddAsync(listId, item.Title, CancellationToken.None);
            created = task.Id;
            if (item.DueDate is { } day)
            {
                await tasks.SetDueAsync(task.Id, day, null, CancellationToken.None);
            }

            return true;
        }
        catch (Exception)
        {
            if (created is { } id)
            {
                await TryDeleteAsync(id);
            }

            return false;
        }
    }

    private async Task TryDeleteAsync(Guid id)
    {
        try
        {
            await tasks.DeleteAsync(id, CancellationToken.None);
        }
        catch (Exception)
        {
            // Die Aufgabe bleibt dann ohne Datum stehen; die Meldung nennt den Fehler.
        }
    }
}
