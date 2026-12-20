using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Huskety.App.ViewModels.Lists;

namespace Huskety.App.Views;

/// <summary>
/// Zeigt die Listen. Das Ziehen einer Zeile mit Maus oder Stift (oberste Ebene und in Ordnern) ruft nur
/// <c>MoveToAsync</c> auf. Per Finger wird gescrollt; dort sortieren die Hoch/Runter-Schaltflaechen.
/// </summary>
public sealed partial class ListsView : UserControl
{
    private const double _dragThreshold = 12;

    private ListItemViewModel? _dragged;
    private ItemsControl? _group;
    private Point _dragStart;

    public ListsView()
    {
        InitializeComponent();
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
            await lists.MoveToAsync(dragged, DropIndex.Compute(RowCenters(group, items.Count), items.IndexOf(dragged), end.Y));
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

    /// <summary>Zeilenmitten je Eintrag, auch bei gescrollter (virtualisierter) Liste.</summary>
    private static List<double?> RowCenters(ItemsControl group, int count)
    {
        var centers = new List<double?>(count);
        for (var i = 0; i < count; i++)
        {
            centers.Add(group.ContainerFromIndex(i) is Control row
                ? row.TranslatePoint(new Point(0, row.Bounds.Height / 2), group)?.Y
                : null);
        }

        return centers;
    }
}
