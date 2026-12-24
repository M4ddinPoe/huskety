using Avalonia.Controls;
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
    }
}
