using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Huskety.App.ViewModels;
using Huskety.App.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.App;

public sealed class App : Avalonia.Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        var viewModel = AppServices.Provider?.GetRequiredService<MainViewModel>()
            ?? throw new InvalidOperationException("AppServices.Provider wurde vom Kopf nicht gesetzt.");
        switch (ApplicationLifetime)
        {
            case IClassicDesktopStyleApplicationLifetime desktop:
                desktop.MainWindow = new MainWindow { DataContext = viewModel };
                break;
            case ISingleViewApplicationLifetime singleView:
                singleView.MainView = new MainView { DataContext = viewModel };
                break;
        }

        viewModel.Lists.LoadCommand.Execute(null);
        base.OnFrameworkInitializationCompleted();
    }
}
