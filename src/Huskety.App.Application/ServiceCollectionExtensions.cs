using Huskety.App.Application.Account;
using Huskety.App.Application.Lists;
using Huskety.App.Application.Notes;
using Huskety.App.Application.Reminders;
using Huskety.App.Application.Sync;
using Huskety.App.Application.Tasks;
using Huskety.App.Application.Today;
using Huskety.App.Application.Trash;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Huskety.App.Application;

public static class ServiceCollectionExtensions
{
    /// <summary>Registriert die Use Cases der App. Die Ports (Repositories) kommen aus der Infrastructure.</summary>
    public static IServiceCollection AddAppApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<WriteGate>();
        services.AddSingleton<IListService, ListService>();
        services.AddSingleton<IFolderService, FolderService>();
        services.AddSingleton<ITaskService, TaskService>();
        services.AddSingleton<INoteService, NoteService>();
        services.AddSingleton<IReminderService, ReminderService>();
        services.AddSingleton<IReminderPlanner, ReminderPlanner>();
        services.AddSingleton<ITodayService, TodayService>();
        services.AddSingleton<TrashPurger>();
        services.AddSingleton<ITrashService, TrashService>();
        services.AddSingleton<IAccountService, AccountService>();
        services.AddSingleton<ISyncCredentials>(provider => (AccountService)provider.GetRequiredService<IAccountService>());
        services.AddSingleton<ISyncService, SyncService>();
        services.AddSingleton<ISignOutService>(provider => (SyncService)provider.GetRequiredService<ISyncService>());
        services.AddSingleton<LiveUpdates>();
        services.AddSingleton<ISyncScheduler, SyncScheduler>();
        services.AddSingleton<INoteVersionService, NoteVersionService>();
        return services;
    }
}
