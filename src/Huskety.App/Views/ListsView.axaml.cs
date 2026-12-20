using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Huskety.App.ViewModels.Lists;

namespace Huskety.App.Views;

/// <summary>
/// Zeigt die Listen. Das Ziehen einer Zeile mit Maus oder Stift ruft nur <c>MoveToAsync</c> auf.
/// Per Finger wird gescrollt; dort sortieren die Hoch/Runter-Schaltflaechen.
/// </summary>
public sealed partial class ListsView : UserControl
{
    private const double _dragThreshold = 12;

    private ListItemViewModel? _dragged;
    private Point _dragStart;

    public ListsView()
    {
        InitializeComponent();
        ListsBox.AddHandler(PointerPressedEvent, OnPointerPressed, handledEventsToo: true);
        ListsBox.AddHandler(PointerReleasedEvent, OnPointerReleased, handledEventsToo: true);
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        var source = e.Source as Visual;
        var onButton = source?.FindAncestorOfType<Button>(includeSelf: true) is not null;
        var row = source?.FindAncestorOfType<ListBoxItem>(includeSelf: true);
        var isTouch = e.Pointer.Type == PointerType.Touch;
        _dragged = !onButton && !isTouch && e.GetCurrentPoint(ListsBox).Properties.IsLeftButtonPressed
            ? row?.DataContext as ListItemViewModel
            : null;
        _dragStart = e.GetPosition(ListsBox);
    }

    private async void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        var dragged = _dragged;
        _dragged = null;
        var end = e.GetPosition(ListsBox);
        if (dragged is null || DataContext is not ListsViewModel lists || Math.Abs(end.Y - _dragStart.Y) < _dragThreshold)
        {
            return;
        }

        await lists.MoveToAsync(dragged, TargetIndex(dragged, end.Y, lists));
    }

    /// <summary>Position unter den uebrigen Zeilen, auch bei gescrollter (virtualisierter) Liste.</summary>
    private int TargetIndex(ListItemViewModel dragged, double y, ListsViewModel lists)
    {
        var centers = new List<double?>(lists.Items.Count);
        for (var i = 0; i < lists.Items.Count; i++)
        {
            centers.Add(RowCenter(i));
        }

        return DropIndex.Compute(centers, lists.Items.IndexOf(dragged), y);
    }

    private double? RowCenter(int index) =>
        ListsBox.ContainerFromIndex(index) is Control row
            ? row.TranslatePoint(new Point(0, row.Bounds.Height / 2), ListsBox)?.Y
            : null;
}
