using Huskety.App.Application;
using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Lists;
using Huskety.App.Application.Reminders;
using Huskety.App.Application.Sync;
using Huskety.App.Application.Tasks;
using Huskety.App.Infrastructure;
using Huskety.App.Tests.Account;
using Huskety.App.Tests.Persistence;
using Huskety.App.Tests.Sync;
using Huskety.App.ViewModels.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.App.Tests.Reminders;

public sealed class ReminderAlarmsCompositionTests : IDisposable
{
    private static readonly CancellationToken _none = CancellationToken.None;
    private readonly TestDatabase _database = new();
    private readonly FakeAlarmScheduler _scheduler = new();

    public void Dispose() => _database.Dispose();

    private ServiceProvider BuildProvider() => new ServiceCollection()
        .AddSingleton<IDatabasePathProvider>(_database)
        .AddAppInfrastructure()
        .AddAppApplication()
        .AddReminderAlarms()
        .AddAppViewModels()
        .AddSingleton<IAlarmScheduler>(_scheduler)
        .AddSingleton<IReminderNotifier, FakeReminderNotifier>()
        .BuildServiceProvider();

    [Fact]
    public async Task AddReminderAlarms_ErinnerungUeberDieUseCasesGesetzt_PlantDenAlarm()
    {
        await using var provider = BuildProvider();
        var alarms = (ReminderAlarms)provider.GetRequiredService<IReminderAlarms>();
        alarms.Start();
        await alarms.Background;
        var list = await provider.GetRequiredService<IListService>().CreateAsync("Liste", _none);
        var task = await provider.GetRequiredService<ITaskService>().AddAsync(list.Id, "Anruf", _none);
        var at = TimeProvider.System.GetLocalNow().DateTime.AddDays(1);

        await provider.GetRequiredService<IReminderService>()
            .SetAsync(task.Id, ReminderDto.At(DateOnly.FromDateTime(at), new TimeOnly(at.Hour, at.Minute)), _none);
        await alarms.Background;

        Assert.Equal(task.Id, Assert.Single(_scheduler.Last.Reminders).TaskId);
    }

    [Fact]
    public async Task AddReminderAlarms_Einstellungen_ZeigenDenHinweisNurOhneGenaueAlarme()
    {
        await using var provider = BuildProvider();
        var settings = provider.GetRequiredService<SettingsViewModel>();

        var withPermission = settings.ShowInexactAlarmsHint;
        _scheduler.CanScheduleExact = false;
        var changed = new List<string?>();
        settings.PropertyChanged += (_, args) => changed.Add(args.PropertyName);
        settings.OpenCommand.Execute(null);

        Assert.False(withPermission);
        Assert.True(settings.ShowInexactAlarmsHint);
        Assert.Contains(nameof(SettingsViewModel.ShowInexactAlarmsHint), changed);
    }

    [Fact]
    public async Task AddReminderAlarms_ErlaubnisVomKopf_WirdBeimSetzenEinerErinnerungErfragt()
    {
        var permission = new CountingPrompt();
        await using var provider = new ServiceCollection()
            .AddSingleton<IDatabasePathProvider>(_database)
            .AddAppInfrastructure()
            .AddAppApplication()
            .AddReminderAlarms()
            .AddSingleton<INotificationPrompt>(permission)
            .BuildServiceProvider();
        var list = await provider.GetRequiredService<IListService>().CreateAsync("Liste", _none);
        var task = await provider.GetRequiredService<ITaskService>().AddAsync(list.Id, "Anruf", _none);

        await provider.GetRequiredService<IReminderService>()
            .SetAsync(task.Id, ReminderDto.At(new DateOnly(2030, 1, 1), new TimeOnly(9, 0)), _none);

        Assert.Equal(1, permission.Requests);
        Assert.NotNull(provider.GetService<IReminderActions>());
    }

    [Fact]
    public async Task AddReminderAlarms_HintergrundabgleichOhneKonto_PlantNeuUndZeigtDenHinweis()
    {
        var log = new RecordingSyncLog();
        await using var provider = new ServiceCollection()
            .AddSingleton<IDatabasePathProvider>(_database)
            .AddAppInfrastructure()
            .AddAppApplication()
            .AddReminderAlarms()
            .AddAppViewModels()
            .AddSingleton<IAlarmScheduler>(_scheduler)
            .AddSingleton<IReminderNotifier, FakeReminderNotifier>()
            .AddSingleton<IBackgroundSyncLog>(log)
            .AddSingleton<ISecretStore, FakeSecretStore>()
            .BuildServiceProvider();

        await provider.GetRequiredService<IBackgroundSync>().RunAsync(_none);

        Assert.Single(_scheduler.Plans);
        Assert.Contains(log.Infos, message => message.Contains("kein Konto", StringComparison.Ordinal));
        Assert.True(provider.GetRequiredService<AccountViewModel>().Ntfy?.ShowBackgroundSyncHint);
    }

    [Fact]
    public async Task AddAppViewModels_OhneHintergrundabgleich_ZeigtKeinenHinweis()
    {
        await using var provider = new ServiceCollection()
            .AddSingleton<IDatabasePathProvider>(_database)
            .AddAppInfrastructure()
            .AddAppApplication()
            .AddAppViewModels()
            .AddSingleton<ISecretStore, FakeSecretStore>()
            .BuildServiceProvider();

        Assert.Null(provider.GetService<IBackgroundSync>());
        Assert.False(provider.GetRequiredService<AccountViewModel>().Ntfy?.ShowBackgroundSyncHint);
    }

    [Fact]
    public void AddReminderAlarms_OhneInfrastructure_NenntDieFehlendeRegistrierung()
    {
        var services = new ServiceCollection();

        var error = Assert.Throws<InvalidOperationException>(() => services.AddReminderAlarms());

        Assert.Contains(nameof(ITaskRepository), error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Settings_OhneAlarmeDesSystems_ZeigenKeinenHinweis()
    {
        var settings = new SettingsViewModel(new NoLanguage(), ["en"]);

        Assert.False(settings.ShowInexactAlarmsHint);
    }

    private sealed class NoLanguage : ILanguageSettings
    {
        public string? Language => null;

        public void Save(string? language)
        {
            // Nicht gebraucht.
        }
    }
}
