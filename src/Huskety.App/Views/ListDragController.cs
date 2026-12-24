using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Huskety.App.ViewModels.Lists;

namespace Huskety.App.Views;

/// <summary>
/// Zieht Listenzeilen innerhalb ihrer Gruppe (oberste Ebene oder Ordner): Die gezogene Zeile folgt dem Zeiger,
/// die uebrigen machen Platz. Gespeichert wird erst beim Loslassen; Escape bricht ab.
/// </summary>
internal sealed class ListDragController
{
    private const double _dragThreshold = 6;

    // Ein Cursor fuer den ganzen Prozess statt eines neuen je Zug; so bleibt kein Handle liegen.
    private static readonly Lazy<Cursor> _dragCursor = new(() => new Cursor(StandardCursorType.DragMove));

    private readonly Control _view;
    private readonly Func<ListItemViewModel, int, Task> _move;
    private readonly Action<Exception> _onFailed;
    private ListDrag? _drag;
    private Point _start;
    private bool _isActive;
    private bool _isFinishing;

    public ListDragController(Control view, Func<ListItemViewModel, int, Task> move, Action<Exception>? onFailed = null)
    {
        _view = view;
        _move = move;
        _onFailed = onFailed ?? ReportFailure;
        view.AddHandler(InputElement.PointerPressedEvent, OnPressed, handledEventsToo: true);
        view.AddHandler(InputElement.PointerMovedEvent, OnMoved, handledEventsToo: true);
        view.AddHandler(InputElement.PointerReleasedEvent, OnReleased, handledEventsToo: true);
        view.PointerCaptureLost += (_, _) => Finish(cancel: true);
        view.AddHandler(InputElement.KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel, handledEventsToo: true);
    }

    private void OnPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_isFinishing || _isActive)
        {
            return;
        }

        _drag = null;
        if (e.Pointer.Type != PointerType.Touch && e.GetCurrentPoint(_view).Properties.IsLeftButtonPressed)
        {
            _drag = FindRow(e.Source as Visual);
            _start = e.GetPosition(_view);
        }
    }

    private void OnMoved(object? sender, PointerEventArgs e)
    {
        if (_drag is null || _isFinishing)
        {
            return;
        }

        var offset = e.GetPosition(_view).Y - _start.Y;
        if (!_isActive)
        {
            if (!ExceedsThreshold(offset))
            {
                return;
            }

            // Nimmt der Zeile den Zeiger ab, damit das Loslassen sie nicht auch noch auswaehlt.
            e.Pointer.Capture(_view);
            _view.Cursor = _dragCursor.Value;
            StartDrag(_drag);
        }

        _drag.MoveBy(offset);
    }

    internal static bool ExceedsThreshold(double offset) => Math.Abs(offset) >= _dragThreshold;

    /// <summary>Beginnt den Zug: die Zeile loest sich optisch aus der Liste.</summary>
    internal void StartDrag(ListDrag drag)
    {
        _drag = drag;
        _isActive = true;
        drag.Begin();
    }

    private void OnReleased(object? sender, PointerReleasedEventArgs e) => Finish(cancel: false);

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (_isActive && e.Key == Key.Escape)
        {
            e.Handled = true;
            Finish(cancel: true);
        }
    }

    // Die Ereignisse sind synchron; FinishAsync faengt jede Ausnahme selbst, die Aufgabe kann also nicht unbeobachtet scheitern.
    private void Finish(bool cancel) => _ = FinishAsync(cancel);

    /// <summary>Beendet den Zug und speichert die neue Position; wirft nie, auch nicht beim Aufraeumen.</summary>
    internal async Task FinishAsync(bool cancel)
    {
        if (_isFinishing)
        {
            return;
        }

        var drag = _drag;
        _drag = null;
        if (drag is null || !_isActive)
        {
            return;
        }

        _isFinishing = true;
        try
        {
            _view.Cursor = null;
            var moved = await drag.SettleAsync(cancel);
            if (moved)
            {
                await _move(drag.Item, drag.Target);
            }
        }
        catch (Exception ex)
        {
            // Speichern fehlgeschlagen: die Zeile springt zurueck (Reset unten), die App laeuft weiter.
            ReportQuietly(ex);
        }
        finally
        {
            _isActive = false;
            _isFinishing = false;
            ResetQuietly(drag);
        }
    }

    private void ReportQuietly(Exception ex)
    {
        try
        {
            _onFailed(ex);
        }
        catch (Exception)
        {
            // Die Meldung darf den Zug nie zusaetzlich scheitern lassen.
        }
    }

    // Nur der Typ, nie die Meldung: sie koennte Listennamen enthalten.
    private static void ReportFailure(Exception ex) =>
        Trace.TraceError("Listenreihenfolge konnte nicht gespeichert werden: {0}", ex.GetType().Name);

    private static void ResetQuietly(ListDrag drag)
    {
        try
        {
            drag.Reset();
        }
        catch (Exception)
        {
            // Aufraeumen darf die App nie beenden; die Zeilen werden beim naechsten Neuaufbau ohnehin ersetzt.
        }
    }

    /// <summary>Findet die Listenzeile samt ihrer Gruppe; der Eingang gehoert zu keiner und laesst sich nicht ziehen.</summary>
    internal static ListDrag? FindRow(Visual? source)
    {
        for (var visual = source; visual is not null; visual = visual.GetVisualParent())
        {
            if (visual is Control { DataContext: ListItemViewModel item } row
                && ItemsControl.ItemsControlFromItemContainer(row) is { ItemsSource: IList<ListItemViewModel> items } group)
            {
                return new ListDrag(group, items, item);
            }
        }

        return null;
    }
}
