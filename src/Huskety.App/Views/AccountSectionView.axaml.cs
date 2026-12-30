using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

namespace Huskety.App.Views;

public sealed partial class AccountSectionView : UserControl
{
    public AccountSectionView()
    {
        InitializeComponent();
        SuccessNotice.PropertyChanged += OnNoticeChanged;
        ErrorNotice.PropertyChanged += OnNoticeChanged;
    }

    /// <summary>Eine neue Meldung steht unter dem Formular; am Handy laege sie sonst ausserhalb des sichtbaren Bereichs.</summary>
    private static void OnNoticeChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == IsVisibleProperty && e.NewValue is true && sender is Control notice)
        {
            Dispatcher.UIThread.Post(() => notice.BringIntoView(), DispatcherPriority.Background);
        }
    }
}
