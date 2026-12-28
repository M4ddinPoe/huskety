namespace Huskety.App.ViewModels;

/// <summary>Was der Nutzer gerade geoeffnet hat; ueberlebt den Neuaufbau der Oberflaeche beim Sprachwechsel.</summary>
public sealed record NavigationState(Guid? ListId, bool TodayShown, bool TrashShown);

public sealed partial class MainViewModel
{
    /// <summary>Das zuletzt angestossene Laden der Aufgaben der gewaehlten Liste.</summary>
    private Task _showing = Task.CompletedTask;

    /// <summary>
    /// Oeffnet die Details einer Aufgabe, etwa aus einer Erinnerungsmeldung (US-501c): erst ihre Liste, dann die Aufgabe.
    /// Gibt es die Liste nicht mehr, ist danach keine gewaehlt; liegt die Aufgabe nicht mehr in ihr, bleibt die Liste offen.
    /// Waehlt der Nutzer waehrenddessen etwas anderes, gilt seine Wahl.
    /// </summary>
    public async Task OpenTaskAsync(Guid listId, Guid taskId)
    {
        if (Lists.Selected?.Id != listId)
        {
            await Lists.RestoreAsync(listId);
        }

        await _showing;
        if (Lists.Selected?.Id == listId)
        {
            Tasks.SelectTask(taskId);
        }
    }

    /// <summary>Sichert die gewaehlte Liste bzw. "Heute"/Papierkorb.</summary>
    public NavigationState CaptureNavigation() => new(Lists.Selected?.Id, IsTodayShown, IsTrashShown);

    /// <summary>Laedt die Listen und stellt die gesicherte Auswahl wieder her; ohne Zustand wird nichts gewaehlt.</summary>
    public async Task RestoreNavigationAsync(NavigationState? state)
    {
        await Lists.RestoreAsync(state?.ListId);
        if (state is { TodayShown: true })
        {
            Today?.SelectCommand.Execute(null);
        }
        else if (state is { TrashShown: true })
        {
            Trash?.SelectCommand.Execute(null);
        }
    }
}
