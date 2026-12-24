using Avalonia.Controls;
using Huskety.App.ViewModels.Lists;

namespace Huskety.App.Views;

/// <summary>
/// Zeigt die Listen, breit als Seitenleiste (<c>sidebar</c>), schmal als ganze Seite (<c>phone</c>).
/// Zeilen lassen sich mit Maus oder Stift ziehen; per Finger wird gescrollt, dort sortieren die Listeneinstellungen.
/// </summary>
public sealed partial class ListsView : UserControl
{
    public ListsView()
    {
        InitializeComponent();
        _ = new ListDragController(this, (item, index) =>
            DataContext is ListsViewModel lists ? lists.MoveToAsync(item, index) : Task.CompletedTask);
    }
}
