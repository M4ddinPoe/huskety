using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Threading;
using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Reminders;
using Huskety.App.Application.Sync;
using Huskety.App.Application.Tasks;
using Huskety.App.Resources;
using Huskety.App.ViewModels;
using Huskety.App.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.App;

public sealed class App : Avalonia.Application
{
    private static (Guid ListId, Guid TaskId)? _pendingOpen;
    private MainViewModel? _current;
    private Task _navigation = Task.CompletedTask;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    /// <summary>
    /// Oeffnet eine Aufgabe, zum Beispiel nach dem Antippen einer Erinnerungsmeldung. Steht die Oberflaeche noch nicht, wird
    /// sie nach dem Aufbau geoeffnet. Aus dem UI-Thread aufrufen.
    /// </summary>
    public static void OpenTask(Guid listId, Guid taskId)
    {
        if (Current is App { _current: not null } app)
        {
            _ = app.OpenTaskAsync(listId, taskId);
            return;
        }

        _pendingOpen = (listId, taskId);
    }

    private static (Guid ListId, Guid TaskId)? TakePendingOpen()
    {
        var open = _pendingOpen;
        _pendingOpen = null;
        return open;
    }

    private async Task OpenTaskAsync(Guid listId, Guid taskId)
    {
        var viewModel = _current;
        try
        {
            await _navigation;
            if (viewModel is not null && ReferenceEquals(viewModel, _current))
            {
                await viewModel.OpenTaskAsync(listId, taskId);
            }
        }
        catch (Exception)
        {
            // Laden fehlgeschlagen: die Oberflaeche zeigt den Stand, den sie hat; der Nutzer kann die Aufgabe selbst oeffnen.
        }
    }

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
                    // Im Hintergrund kann eine Meldung Aufgaben abgehakt haben (US-501c).
                    _ = _current?.ShowRemoteChangesAsync();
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

        _navigation = viewModel.RestoreNavigationAsync(restore);
        if (TakePendingOpen() is { } open)
        {
            _ = OpenTaskAsync(open.ListId, open.TaskId);
        }

        _ = viewModel.Trash?.InitializeAsync();
        AppServices.Provider?.GetService<ISyncScheduler>()?.Start();
        // Nur Android registriert Alarme des Systems (US-501b).
        AppServices.Provider?.GetService<IReminderAlarms>()?.Start();
        // Nur der Desktop meldet bei geoeffneter App selbst (US-502a).
        AppServices.Provider?.GetService<IDesktopReminders>()?.Start();
        ShowMissedReminders(viewModel);
    }

    /// <summary>Nur der Desktop zeigt beim Start, woran er erinnert haette (US-502b); gelesen wird nur beim ersten Aufbau.</summary>
    private static void ShowMissedReminders(MainViewModel viewModel)
    {
        if (viewModel.MissedReminders is { } missed
            && AppServices.Provider?.GetService<IMissedReminders>() is { } reminders
            && AppServices.Provider.GetService<ITaskService>() is { } tasks)
        {
            _ = missed.AttachAsync(reminders, tasks, viewModel.ShowRemoteChangesAsync);
        }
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
