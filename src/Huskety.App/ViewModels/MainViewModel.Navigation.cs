namespace Huskety.App.ViewModels;

/// <summary>Was der Nutzer gerade geoeffnet hat; ueberlebt den Neuaufbau der Oberflaeche beim Sprachwechsel.</summary>
public sealed record NavigationState(Guid? ListId, bool TodayShown, bool TrashShown);

public sealed partial class MainViewModel
{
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
