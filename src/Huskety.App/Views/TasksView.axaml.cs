using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Huskety.App.ViewModels.Tasks;

namespace Huskety.App.Views;

/// <summary>
/// Zeigt die Aufgaben. Eine Zeile laesst sich in der eigenen Reihenfolge ziehen: mit Maus oder Stift sofort,
/// per Finger nach langem Druck (sonst wird gescrollt). Waehrend der Datumssortierung ist das Ziehen gesperrt.
/// Beim Ziehen hebt sich die Zeile ab und folgt dem Zeiger, die anderen machen an der Zielposition Platz.
/// Die View ruft nur <c>ReorderOpenAsync</c> auf.
/// </summary>
public sealed partial class TasksView : UserControl
{
    private const double _dragThreshold = 12;
    private static readonly TimeSpan _longPress = TimeSpan.FromMilliseconds(500);

    private readonly DispatcherTimer _pressTimer = new() { Interval = _longPress };
    private TaskItemViewModel? _dragged;
    private RowDrag? _drag;
    private Point _dragStart;
    private IPointer? _pointer;
    private bool _armed;
    private bool _settling;

    public TasksView()
    {
        InitializeComponent();
        _pressTimer.Tick += (_, _) =>
        {
            _pressTimer.Stop();
            _armed = _dragged is not null;

            // Der Finger gehoert nun dem Ziehen: Wer den Zeiger haelt, den scrollt die Liste nicht mit.
            _pointer?.Capture(this);
            BeginDrag();
        };
        AddHandler(PointerPressedEvent, OnPointerPressed, handledEventsToo: true);
        AddHandler(PointerMovedEvent, OnPointerMoved, handledEventsToo: true);
        AddHandler(PointerReleasedEvent, OnPointerReleased, handledEventsToo: true);
        AddHandler(PointerCaptureLostEvent, (_, _) => CancelPending(), handledEventsToo: true);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        CancelPending();
        base.OnDetachedFromVisualTree(e);
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        CancelPending();

        // Solange die letzte Zeile noch einrastet, wuerde ein neuer Zug dieselben Zeilen verschieben.
        if (_settling
            || DataContext is not TasksViewModel { CanReorder: true }
            || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed
            || FindRow(e.Source as Visual) is not { IsCompleted: false } row)
        {
            return;
        }

        _dragged = row;
        _pointer = e.Pointer;
        _dragStart = e.GetPosition(TaskItems);
        if (e.Pointer.Type == PointerType.Touch)
        {
            _pressTimer.Start();
            return;
        }

        // Maus und Stift sind sofort bereit; der Zeiger wird erst bei Erreichen der Ziehschwelle gehalten,
        // damit ein einfacher Klick weiterhin die Details oeffnet.
        _armed = true;
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        var offset = e.GetPosition(TaskItems).Y - _dragStart.Y;
        if (_armed && _pointer == e.Pointer && _drag is null && Math.Abs(offset) >= _dragThreshold)
        {
            e.Pointer.Capture(this);
            BeginDrag();
        }

        if (!_armed && _pressTimer.IsEnabled && Math.Abs(offset) >= _dragThreshold)
        {
            CancelPending();
        }

        if (_drag is not null && _pointer == e.Pointer)
        {
            _drag.MoveBy(offset);
        }
    }

    /// <summary>Loest die Zeile optisch aus der Liste; ab jetzt zeigt die Liste, wo sie beim Loslassen landet.</summary>
    private void BeginDrag()
    {
        if (!_armed || _drag is not null || _dragged is null || DataContext is not TasksViewModel tasks)
        {
            return;
        }

        var open = tasks.Sections.Open;
        var index = open.IndexOf(_dragged);
        if (index < 0)
        {
            return;
        }

        _drag = new RowDrag(Enumerable.Range(0, open.Count).Select(TaskItems.ContainerFromIndex).ToList(), index);
        _drag.Begin();
    }

    private async void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (e.Pointer != _pointer)
        {
            return;
        }

        var dragged = _dragged;
        var drag = _drag;
        _drag = null;
        CancelPending();
        if (drag is null || dragged is null || DataContext is not TasksViewModel tasks)
        {
            return;
        }

        _settling = true;
        try
        {
            // Fehler beim Speichern meldet das ViewModel selbst (SortFailed); die Zeilen springen dann zurueck.
            if (await drag.SettleAsync(cancel: false))
            {
                await tasks.ReorderOpenAsync(dragged, drag.Target);
            }
        }
        finally
        {
            drag.Reset();
            _settling = false;
        }
    }

    private void CancelPending()
    {
        _pressTimer.Stop();
        _drag?.Reset();
        _drag = null;
        _dragged = null;
        _pointer = null;
        _armed = false;
    }

    /// <summary>Die Zeile unter dem Zeiger; der Haken startet kein Ziehen.</summary>
    private static TaskItemViewModel? FindRow(Visual? source)
    {
        for (var visual = source; visual is not null; visual = visual.GetVisualParent())
        {
            if (visual is CheckBox)
            {
                return null;
            }

            if (visual is TaskRowView { DataContext: TaskItemViewModel item })
            {
                return item;
            }
        }

        return null;
    }
}
