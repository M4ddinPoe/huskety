using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Threading;
using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Reminders;
using Huskety.App.Application.Sync;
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
            activatable.Activated += (_, args) =>
            {
                _current?.Today?.Refresh();
                if (args.Kind == ActivationKind.Background)
                {
                    SetForeground(true);
                }
            };
            // Android: Im Hintergrund ist die Live-Verbindung getrennt (US-408).
            activatable.Deactivated += (_, args) =>
            {
                if (args.Kind == ActivationKind.Background)
                {
                    SetForeground(false);
                }
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static void SetForeground(bool foreground) =>
        AppServices.Provider?.GetService<ISyncScheduler>()?.SetForeground(foreground);

    /// <summary>Desktop: minimiert oder geschlossen ist die Live-Verbindung getrennt (US-408).</summary>
    private static void TrackForeground(Window window)
    {
        window.PropertyChanged += (_, args) =>
        {
            if (args.Property == Window.WindowStateProperty)
            {
                SetForeground(window.WindowState != WindowState.Minimized);
            }
        };
        window.Closed += (_, _) => SetForeground(false);
    }

    private static MainViewModel CreateViewModel()
    {
        var provider = AppServices.Provider
            ?? throw new InvalidOperationException("AppServices.Configure wurde vom Kopf nicht aufgerufen.");
        LanguageCatalog.Apply(provider.GetRequiredService<ILanguageSettings>().Language);
        return provider.GetRequiredService<MainViewModel>();
    }

    /// <summary>Zeigt die Oberflaeche neu; die Texte der Ansichten werden beim Laden gelesen, daher werden sie neu gebaut.</summary>
    private void Present(MainViewModel viewModel, NavigationState? restore = null)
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
                    TrackForeground(desktop.MainWindow);
                }

                desktop.MainWindow.DataContext = viewModel;
                desktop.MainWindow.Content = view;
                break;
            case ISingleViewApplicationLifetime singleView:
                singleView.MainView = view;
                break;
        }

        viewModel.Today?.Refresh();

        if (viewModel.Settings is { } settings)
        {
            settings.LanguageChanged += (_, _) => Dispatcher.UIThread.Post(ChangeLanguage);
        }

        if (viewModel.Settings?.Theme is { } theme)
        {
            ApplyTheme(theme.Mode);
            theme.ThemeChanged += (_, _) => ApplyTheme(theme.Mode);
        }

        _ = viewModel.RestoreNavigationAsync(restore);
        _ = viewModel.Trash?.InitializeAsync();
        AppServices.Provider?.GetService<ISyncScheduler>()?.Start();
        // Nur Android registriert Alarme des Systems (US-501b).
        AppServices.Provider?.GetService<IReminderAlarms>()?.Start();
    }

    private void ApplyTheme(ThemeMode mode) => RequestedThemeVariant = mode switch
    {
        ThemeMode.Light => ThemeVariant.Light,
        ThemeMode.Dark => ThemeVariant.Dark,
        _ => ThemeVariant.Default,
    };

    /// <summary>Baut die Oberflaeche in der neuen Sprache neu auf; die gewaehlte Liste bzw. "Heute"/Papierkorb bleibt erhalten.</summary>
    private void ChangeLanguage()
    {
        var state = _current?.CaptureNavigation();
        AppServices.Rebuild();
        var viewModel = CreateViewModel();
        viewModel.Settings?.OpenCommand.Execute(null);
        Present(viewModel, state);
    }
}
