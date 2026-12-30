using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Platform;
using Avalonia.Threading;

namespace Huskety.App.Views;

/// <summary>
/// Haelt Eingabefelder ueber der Bildschirmtastatur (Android): Solange sie offen ist, bekommt die Ansicht unten so viel
/// Innenabstand, wie die Tastatur verdeckt, und das Feld mit dem Fokus wird in den sichtbaren Teil gescrollt.
/// Verkleinert das System das Fenster selbst, verdeckt die Tastatur nichts und der Abstand bleibt 0.
/// Am Desktop gibt es keine Bildschirmtastatur; dort passiert nichts.
/// </summary>
internal sealed class SoftKeyboardSpace
{
    private readonly UserControl _view;
    private IInputPane? _pane;

    private SoftKeyboardSpace(UserControl view) => _view = view;

    /// <summary>Verfolgt die Tastatur, solange <paramref name="view"/> angezeigt wird.</summary>
    public static void Track(UserControl view)
    {
        var space = new SoftKeyboardSpace(view);
        view.AttachedToVisualTree += (_, _) => space.Attach();
        view.DetachedFromVisualTree += (_, _) => space.Detach();
    }

    /// <summary>Wie weit die Tastatur den unteren Rand der Ansicht ueberdeckt (in Koordinaten des Fensters).</summary>
    internal static double Covered(double viewBottom, Rect occluded, bool isOpen) =>
        isOpen && occluded.Height > 0 ? Math.Max(0, viewBottom - occluded.Top) : 0;

    private void Attach()
    {
        Detach();
        _pane = TopLevel.GetTopLevel(_view)?.InputPane;
        if (_pane is not null)
        {
            _pane.StateChanged += OnStateChanged;
        }
    }

    private void Detach()
    {
        if (_pane is not null)
        {
            _pane.StateChanged -= OnStateChanged;
        }

        _pane = null;
        _view.ClearValue(UserControl.PaddingProperty);
    }

    private void OnStateChanged(object? sender, InputPaneStateEventArgs e)
    {
        var space = CoveredNow();
        if (space > 0)
        {
            _view.Padding = new Thickness(0, 0, 0, space);
            Dispatcher.UIThread.Post(BringFocusIntoView, DispatcherPriority.Background);
        }
        else
        {
            _view.ClearValue(UserControl.PaddingProperty);
        }
    }

    private double CoveredNow()
    {
        if (_pane is null || TopLevel.GetTopLevel(_view) is not { } topLevel
            || _view.TranslatePoint(new Point(0, _view.Bounds.Height), topLevel) is not { } bottom)
        {
            return 0;
        }

        return Covered(bottom.Y, _pane.OccludedRect, _pane.State == InputPaneState.Open);
    }

    /// <summary>Nach dem neuen Layout: Die umgebende ScrollViewer schiebt das Feld mit dem Fokus ueber die Tastatur.</summary>
    private void BringFocusIntoView()
    {
        if (TopLevel.GetTopLevel(_view)?.FocusManager?.GetFocusedElement() is Control focused)
        {
            focused.BringIntoView();
        }
    }
}
