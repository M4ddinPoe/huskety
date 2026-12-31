using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Account;
using Huskety.App.Application.Ai;
using Huskety.App.Application.Export;
using Huskety.App.Application.Import;
using Huskety.App.Application.Lists;
using Huskety.App.Application.Notes;
using Huskety.App.Application.Ntfy;
using Huskety.App.Application.Reminders;
using Huskety.App.Application.Scan;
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
        services.AddSingleton<INtfyService, NtfyService>();
        services.AddSingleton<IAiAccessService, AiAccessService>();
        services.AddSingleton<IScanService, ScanService>();
        services.AddSingleton<IExportService, ExportService>();
        services.AddSingleton<LocalImportService>();
        services.AddSingleton<IImportService, ImportService>();
        return services;
    }

    /// <summary>
    /// Fuer Koepfe mit Alarmen des Systems (Android): registriert <see cref="IReminderAlarms"/>, die Aktionen der Meldung
    /// (<see cref="IReminderActions"/>) und meldet jedes lokale Speichern
    /// von Aufgaben und Listen, damit neu geplant wird. Dazu der Abgleich im Hintergrund (<see cref="IBackgroundSync"/>, US-504).
    /// Nach <c>AddAppInfrastructure</c> aufrufen; <see cref="IAlarmScheduler"/>, <see cref="IReminderNotifier"/> und
    /// <see cref="IBackgroundSyncLog"/> kommen vom Kopf (ohne eigenes Protokoll wird nicht protokolliert).
    /// </summary>
    public static IServiceCollection AddReminderAlarms(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<LocalDataSignal>();
        Decorate<ITaskRepository>(services, (inner, provider) =>
            new SignalingTaskRepository(inner, provider.GetRequiredService<LocalDataSignal>()));
        Decorate<ITodoListRepository>(services, (inner, provider) =>
            new SignalingListRepository(inner, provider.GetRequiredService<LocalDataSignal>()));
        services.AddSingleton<ReminderNotices>();
        services.AddSingleton<IReminderAlarms, ReminderAlarms>();
        services.AddSingleton<IReminderActions, ReminderActions>();
        services.TryAddSingleton<IBackgroundSyncLog, SilentBackgroundSyncLog>();
        services.AddSingleton<IBackgroundSync, BackgroundSync>();
        return services;
    }

    /// <summary>
    /// Fuer den Desktop (US-502a): registriert <see cref="IDesktopReminders"/>, die bei geoeffneter App jede Minute meldet, was seit
    /// <paramref name="startedAt"/> faellig wurde. <see cref="IReminderNotifier"/> kommt vom Kopf, <see cref="IShownReminderStore"/>
    /// aus der Infrastructure. Dazu <see cref="IMissedReminders"/> fuer die verpassten Erinnerungen vor dem Start (US-502b).
    /// </summary>
    public static IServiceCollection AddDesktopReminders(this IServiceCollection services, DateTimeOffset startedAt)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<ReminderNotices>();
        services.AddSingleton(new DesktopReminderStart(startedAt));
        services.AddSingleton<IDesktopReminders, DesktopReminderLoop>();
        services.AddSingleton<ReminderNoticeLookup>();
        services.AddSingleton<IMissedReminders, MissedReminders>();
        return services;
    }

    private static void Decorate<TService>(IServiceCollection services, Func<TService, IServiceProvider, TService> wrap)
        where TService : class
    {
        var original = services.LastOrDefault(descriptor => descriptor.ServiceType == typeof(TService))
            ?? throw new InvalidOperationException($"{typeof(TService).Name} ist nicht registriert; zuerst AddAppInfrastructure aufrufen.");
        services.Remove(original);
        services.AddSingleton(provider => wrap(Create<TService>(original, provider), provider));
    }

    private static TService Create<TService>(ServiceDescriptor descriptor, IServiceProvider provider)
        where TService : class =>
        (TService)(descriptor.ImplementationInstance
            ?? descriptor.ImplementationFactory?.Invoke(provider)
            ?? ActivatorUtilities.CreateInstance(provider, descriptor.ImplementationType!));
}
