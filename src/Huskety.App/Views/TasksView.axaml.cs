using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Huskety.App.ViewModels.Tasks;

namespace Huskety.App.Views;

/// <summary>
/// Zeigt die Aufgaben. Eine Zeile laesst sich in der eigenen Reihenfolge ziehen: mit Maus oder Stift sofort,
/// per Finger nach langem Druck (sonst wird gescrollt). Waehrend der Datumssortierung ist das Ziehen gesperrt.
/// Die View ruft nur <c>ReorderAsync</c> auf.
/// </summary>
public sealed partial class TasksView : UserControl
{
    private const double _dragThreshold = 12;
    private static readonly TimeSpan _longPress = TimeSpan.FromMilliseconds(500);

    private readonly DispatcherTimer _pressTimer = new() { Interval = _longPress };
    private TaskItemViewModel? _dragged;
    private Point _dragStart;
    private IPointer? _pointer;
    private bool _armed;

    public TasksView()
    {
        InitializeComponent();
        _pressTimer.Tick += (_, _) =>
        {
            _pressTimer.Stop();
            _armed = _dragged is not null;

            // Der Finger gehoert nun dem Ziehen: Wer den Zeiger haelt, den scrollt die Liste nicht mit.
            _pointer?.Capture(this);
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
        if (DataContext is not TasksViewModel { CanReorder: true }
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
        // damit Klicks auf Links oder andere Bedienelemente nicht verloren gehen.
        _armed = true;
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (_armed && _pointer == e.Pointer && e.Pointer.Type != PointerType.Touch && e.Pointer.Captured is null
            && Math.Abs(e.GetPosition(TaskItems).Y - _dragStart.Y) >= _dragThreshold)
        {
            e.Pointer.Capture(this);
        }

        if (!_armed && _pressTimer.IsEnabled && Math.Abs(e.GetPosition(TaskItems).Y - _dragStart.Y) >= _dragThreshold)
        {
            CancelPending();
        }
    }

    private async void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (e.Pointer != _pointer)
        {
            return;
        }

        var dragged = _dragged;
        var armed = _armed;
        var end = e.GetPosition(TaskItems);
        var start = _dragStart;
        CancelPending();
        if (!armed || dragged is null || DataContext is not TasksViewModel tasks)
        {
            return;
        }

        if (Math.Abs(end.Y - start.Y) >= _dragThreshold)
        {
            var open = tasks.Sections.Open;
            var index = DropIndex.Compute(RowCenters.Of(TaskItems, open.Count), open.IndexOf(dragged), end.Y);
            await tasks.ReorderOpenAsync(dragged, index);
        }
    }

    private void CancelPending()
    {
        _pressTimer.Stop();
        _dragged = null;
        _pointer = null;
        _armed = false;
    }

    /// <summary>Die Zeile unter dem Zeiger; Bedienelemente (Haken, Eingabefelder, Schaltflaechen) starten kein Ziehen.</summary>
    private static TaskItemViewModel? FindRow(Visual? source)
    {
        for (var visual = source; visual is not null; visual = visual.GetVisualParent())
        {
            // ContentControl = Notiz-/Zeitplan-Vorlagen (Links, Vorschau, Erinnerung): kein Ziehen daraus.
            if (visual is Button or TextBox or ComboBox or CheckBox or DatePicker or TimePicker or ContentControl)
            {
                return null;
            }

            if (visual is Control { DataContext: TaskItemViewModel item } && visual is ContentPresenter)
            {
                return item;
            }
        }

        return null;
    }
}
