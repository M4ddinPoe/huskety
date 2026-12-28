using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Notes;
using Huskety.App.Application.Reminders;
using Huskety.App.Application.Tasks;
using Huskety.App.ViewModels;
using Huskety.App.ViewModels.Lists;
using Huskety.App.ViewModels.Settings;
using Huskety.App.ViewModels.Sync;
using Huskety.App.ViewModels.Tasks;
using Huskety.App.ViewModels.Today;
using Huskety.App.ViewModels.Trash;
using Microsoft.Extensions.DependencyInjection;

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
        services.AddSingleton<SettingsViewModel>();
        services.AddSingleton<SyncIndicatorViewModel>();
        services.AddSingleton<MainViewModel>();
        return services;
    }
}
