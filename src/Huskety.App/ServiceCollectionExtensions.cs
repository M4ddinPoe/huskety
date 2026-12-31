using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Export;
using Huskety.App.Application.Import;
using Huskety.App.Application.Notes;
using Huskety.App.Application.Reminders;
using Huskety.App.Application.Tasks;
using Huskety.App.Export;
using Huskety.App.Reminders;
using Huskety.App.ViewModels;
using Huskety.App.ViewModels.Lists;
using Huskety.App.ViewModels.Reminders;
using Huskety.App.ViewModels.Scan;
using Huskety.App.ViewModels.Settings;
using Huskety.App.ViewModels.Sync;
using Huskety.App.ViewModels.Tasks;
using Huskety.App.ViewModels.Today;
using Huskety.App.ViewModels.Trash;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Huskety.App;

public static class ServiceCollectionExtensions
{
    /// <summary>Registriert die ViewModels der gemeinsamen Oberflaeche.</summary>
    public static IServiceCollection AddAppViewModels(this IServiceCollection services)
    {
        services.AddSingleton<ListsViewModel>();
        services.AddSingleton(provider => new TasksViewModel(
            provider.GetRequiredService<ITaskService>(),
            provider.GetService<INoteService>(),
            provider.GetService<IReminderService>(),
            provider.GetService<IDateRecognizer>(),
            provider.GetService<TimeProvider>())
        {
            NoteVersions = provider.GetService<INoteVersionService>(),
        });
        services.AddSingleton<TodayViewModel>();
        services.AddSingleton<TrashViewModel>();
        services.AddSingleton<ThemeSettingsViewModel>();
        services.AddSingleton<AccountViewModel>();
        services.TryAddSingleton<IExportFileSaver, StorageExportFileSaver>();
        services.AddSingleton<ExportViewModel>();
        services.TryAddSingleton<IImportFilePicker, StorageImportFilePicker>();
        services.AddSingleton<ImportViewModel>();
        services.AddSingleton(provider => new SettingsViewModel(
            provider.GetRequiredService<ILanguageSettings>(),
            provider.GetRequiredService<ThemeSettingsViewModel>(),
            provider.GetService<AccountViewModel>(),
            provider.GetService<IReminderAlarms>())
        {
            // Ohne den Use Case (Application nicht registriert) gibt es keinen Knopf.
            Export = provider.GetService<IExportService>() is null ? null : provider.GetRequiredService<ExportViewModel>(),
            Import = provider.GetService<IImportService>() is null ? null : provider.GetRequiredService<ImportViewModel>(),
        });
        services.AddSingleton<SyncIndicatorViewModel>();

        // Nur mit einer Foto-Quelle des Kopfes (US-603c); ohne sie gibt es weder Karte noch Knopf.
        services.AddSingleton<ScanViewModel>();
        services.AddSingleton(provider => new MainViewModel(
            provider.GetRequiredService<ListsViewModel>(),
            provider.GetRequiredService<TasksViewModel>(),
            provider.GetService<TodayViewModel>(),
            provider.GetService<TrashViewModel>(),
            provider.GetService<SettingsViewModel>(),
            provider.GetService<SyncIndicatorViewModel>())
        {
            Reminders = provider.GetService<ReminderBannersViewModel>(),
            MissedReminders = provider.GetService<MissedRemindersViewModel>(),
            Scan = provider.GetService<IScanPhotoSource>() is null ? null : provider.GetRequiredService<ScanViewModel>(),
        });
        return services;
    }

    /// <summary>
    /// Desktop (US-502a): Erinnerungen ueber <paramref name="notices"/>, die Leisten im Fenster zeigt das Hauptfenster.
    /// <paramref name="notices"/> legt der Kopf einmal an; der Container gibt die Instanzen beim Neuaufbau nicht frei.
    /// </summary>
    public static IServiceCollection AddDesktopReminderNotices(this IServiceCollection services, DesktopReminderNotices notices)
    {
        ArgumentNullException.ThrowIfNull(notices);
        services.AddSingleton(notices.Banners);
        services.AddSingleton(notices.Missed);
        services.AddSingleton(notices.Notifier);
        return services;
    }
}
