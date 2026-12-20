using CommunityToolkit.Mvvm.ComponentModel;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels;

/// <summary>Hauptfenster der leeren App. Weitere Inhalte folgen mit den naechsten Stories.</summary>
public sealed class MainViewModel : ObservableObject
{
    public string Title { get; } = Strings.AppTitle;

    public string EmptyStateText { get; } = Strings.EmptyStateText;
}
