using Avalonia.Controls;
using Huskety.App.ViewModels.Reminders;

namespace Huskety.App.Views;

/// <summary>Leiste der verpassten Erinnerungen (US-502b); schliesst das Flyout, wenn das ViewModel darum bittet.</summary>
public sealed partial class MissedRemindersView : UserControl
{
    private MissedRemindersViewModel? _viewModel;

    public MissedRemindersView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Track(DataContext as MissedRemindersViewModel);
        // Das ViewModel lebt laenger als die Ansicht (Neuaufbau nach Sprachwechsel), daher nur angehaengt abonnieren.
        AttachedToVisualTree += (_, _) => Track(DataContext as MissedRemindersViewModel);
        DetachedFromVisualTree += (_, _) => Track(null);
    }

    private void Track(MissedRemindersViewModel? viewModel)
    {
        if (_viewModel is not null)
        {
            _viewModel.CloseRequested -= OnCloseRequested;
        }

        _viewModel = viewModel;
        if (_viewModel is not null)
        {
            _viewModel.CloseRequested += OnCloseRequested;
        }
    }

    private void OnCloseRequested(object? sender, EventArgs e) => ShowButton.Flyout?.Hide();
}
