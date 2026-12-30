using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Huskety.App.ViewModels;

namespace Huskety.App.Views;

public sealed partial class MainView : UserControl
{
    private const double _narrowBelow = 720;
    private const double _compactBelow = 900;

    public MainView()
    {
        InitializeComponent();
        SizeChanged += (_, args) =>
        {
            if (DataContext is MainViewModel model)
            {
                model.IsNarrow = args.NewSize.Width < _narrowBelow;
                model.IsCompact = args.NewSize.Width < _compactBelow;
            }
        };
        KeyDown += OnShortcut;
        SoftKeyboardSpace.Track(this);
    }

    /// <summary>Strg+N setzt den Fokus in das Feld fuer eine neue Aufgabe.</summary>
    private void OnShortcut(object? sender, KeyEventArgs args)
    {
        if (args.Key != Key.N || args.KeyModifiers != KeyModifiers.Control)
        {
            return;
        }

        var box = this.GetVisualDescendants()
            .OfType<TextBox>()
            .FirstOrDefault(text => text.Classes.Contains("newTask") && text.IsEffectivelyVisible);
        if (box is not null)
        {
            box.Focus();
            args.Handled = true;
        }
    }
}
