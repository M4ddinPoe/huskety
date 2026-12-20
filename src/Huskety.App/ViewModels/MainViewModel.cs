using CommunityToolkit.Mvvm.ComponentModel;
using Huskety.App.Resources;
using Huskety.App.ViewModels.Lists;

namespace Huskety.App.ViewModels;

/// <summary>Hauptfenster der App. Weitere Bereiche folgen mit den naechsten Stories.</summary>
public sealed class MainViewModel(ListsViewModel lists) : ObservableObject
{
    public string Title { get; } = Strings.AppTitle;

    public string EmptyStateText { get; } = Strings.EmptyStateText;

    public ListsViewModel Lists { get; } = lists;
}
