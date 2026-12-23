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
        AddHandler(PointerPressedEvent, OnPointerPressed, handledEventsToo: true);
        AddHandler(PointerReleasedEvent, OnPointerReleased, handledEventsToo: true);
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        _dragged = null;
        _group = null;
        var source = e.Source as Visual;
        var button = source?.FindAncestorOfType<Button>(includeSelf: true);
        var onButton = button is not null && !button.Classes.Contains("rowSelect");
        if (onButton || e.Pointer.Type == PointerType.Touch || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }

        (_dragged, _group) = FindRow(source);
        if (_group is not null)
        {
            _dragStart = e.GetPosition(_group);
        }
    }

    private async void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        var dragged = _dragged;
        var group = _group;
        _dragged = null;
        _group = null;
        if (dragged is null || group is null || DataContext is not ListsViewModel lists)
        {
            return;
        }

        var end = e.GetPosition(group);
        if (Math.Abs(end.Y - _dragStart.Y) >= _dragThreshold && group.ItemsSource is IList<ListItemViewModel> items)
        {
            await lists.MoveToAsync(dragged, DropIndex.Compute(RowCenters.Of(group, items.Count), items.IndexOf(dragged), end.Y));
        }
    }

    /// <summary>Findet die Listenzeile samt der Gruppe (Wurzel-ListBox oder Ordner-ItemsControl), die sie enthaelt.</summary>
    private static (ListItemViewModel?, ItemsControl?) FindRow(Visual? source)
    {
        for (var visual = source; visual is not null; visual = visual.GetVisualParent())
        {
            if (visual is Control { DataContext: ListItemViewModel item } row
                && ItemsControl.ItemsControlFromItemContainer(row) is { } group)
            {
                return (item, group);
            }
        }

        return (null, null);
    }
}
