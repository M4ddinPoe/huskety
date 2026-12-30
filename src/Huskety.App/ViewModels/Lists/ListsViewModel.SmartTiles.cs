using CommunityToolkit.Mvvm.ComponentModel;
using Huskety.App.ViewModels.Scan;
using Huskety.App.ViewModels.Today;
using Huskety.App.ViewModels.Trash;

namespace Huskety.App.ViewModels.Lists;

public sealed partial class ListsViewModel
{
    /// <summary>Die Kachel "Heute" ueber dem Eingang; wird vom Hauptfenster gesetzt.</summary>
    [ObservableProperty]
    private TodayViewModel? _today;

    /// <summary>Der Eintrag "Papierkorb" unter den Listen; wird vom Hauptfenster gesetzt.</summary>
    [ObservableProperty]
    private TrashViewModel? _trash;

    /// <summary>Die Karte bzw. der Knopf "Zettel scannen"; wird vom Hauptfenster gesetzt, null ohne Foto-Quelle.</summary>
    [ObservableProperty]
    private ScanViewModel? _scan;
}
