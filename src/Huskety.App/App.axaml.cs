using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Huskety.App.Application.Abstractions;
using Huskety.App.Resources;
using Huskety.App.ViewModels;
using Huskety.App.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.App;

public sealed class App : Avalonia.Application
{
    private MainViewModel? _current;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        Present(CreateViewModel());
        if (ApplicationLifetime is ISingleViewApplicationLifetime
            && TryGetFeature(typeof(IActivatableLifetime)) is IActivatableLifetime activatable)
        {
            activatable.Activated += (_, _) => _current?.Today?.Refresh();
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static MainViewModel CreateViewModel()
    {
        var provider = AppServices.Provider
            ?? throw new InvalidOperationException("AppServices.Configure wurde vom Kopf nicht aufgerufen.");
        LanguageCatalog.Apply(provider.GetRequiredService<ILanguageSettings>().Language);
        return provider.GetRequiredService<MainViewModel>();
    }

    /// <summary>Zeigt die Oberflaeche neu; die Texte der Ansichten werden beim Laden gelesen, daher werden sie neu gebaut.</summary>
    private void Present(MainViewModel viewModel)
    {
        _current = viewModel;
        var view = new MainView { DataContext = viewModel };
        switch (ApplicationLifetime)
        {
            case IClassicDesktopStyleApplicationLifetime desktop:
                if (desktop.MainWindow is null)
                {
                    desktop.MainWindow = new MainWindow();
                    desktop.MainWindow.Activated += (_, _) => _current?.Today?.Refresh();
                }

                desktop.MainWindow.DataContext = viewModel;
                desktop.MainWindow.Content = view;
                break;
            case ISingleViewApplicationLifetime singleView:
                singleView.MainView = view;
                viewModel.Today?.Refresh();
                break;
        }

        if (viewModel.Settings is { } settings)
        {
            settings.LanguageChanged += (_, _) => Dispatcher.UIThread.Post(ChangeLanguage);
        }

        viewModel.Lists.LoadCommand.Execute(null);
        _ = viewModel.Trash?.InitializeAsync();
    }

    private void ChangeLanguage()
    {
        AppServices.Rebuild();
        var viewModel = CreateViewModel();
        viewModel.Settings?.OpenCommand.Execute(null);
        Present(viewModel);
    }
}
