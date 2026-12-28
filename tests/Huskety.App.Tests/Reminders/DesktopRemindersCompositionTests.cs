using Huskety.App.Application;
using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Reminders;
using Huskety.App.Infrastructure;
using Huskety.App.Reminders;
using Huskety.App.Tests.Persistence;
using Huskety.App.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.App.Tests.Reminders;

public sealed class DesktopRemindersCompositionTests : IDisposable
{
    private readonly TestDatabase _database = new();
    private readonly DesktopReminderNotices _notices = new();

    public void Dispose() => _database.Dispose();

    private ServiceProvider BuildProvider() => new ServiceCollection()
        .AddSingleton<IDatabasePathProvider>(_database)
        .AddAppInfrastructure()
        .AddAppApplication()
        .AddDesktopReminders(TimeProvider.System.GetUtcNow())
        .AddDesktopReminderNotices(_notices)
        .AddAppViewModels()
        .BuildServiceProvider();

    [Fact]
    public async Task AddDesktopReminders_MitLeisten_StartetDieSchleifeUndZeigtDieLeistenImFenster()
    {
        await using var provider = BuildProvider();

        var loop = Assert.IsType<DesktopReminderLoop>(provider.GetRequiredService<IDesktopReminders>());
        loop.Start();
        await loop.Background;

        Assert.Same(_notices.Banners, provider.GetRequiredService<MainViewModel>().Reminders);
        Assert.Same(_notices.Notifier, provider.GetRequiredService<IReminderNotifier>());
    }

    [Fact]
    public async Task AddDesktopReminders_NeuaufbauDerDienste_BehaeltDieLeisten()
    {
        await using (var first = BuildProvider())
        {
            first.GetRequiredService<MainViewModel>().Reminders!.Show(
                new ReminderNoticeDto(Guid.CreateVersion7(), Guid.CreateVersion7(), "Anruf", "Liste", false));
        }

        await using var second = BuildProvider();

        Assert.Single(second.GetRequiredService<MainViewModel>().Reminders!.Visible);
    }

    [Fact]
    public void AddAppViewModels_OhneLeisten_HatKeineErinnerungsleisten()
    {
        using var provider = new ServiceCollection()
            .AddSingleton<IDatabasePathProvider>(_database)
            .AddAppInfrastructure()
            .AddAppApplication()
            .AddAppViewModels()
            .BuildServiceProvider();

        Assert.Null(provider.GetRequiredService<MainViewModel>().Reminders);
        Assert.Null(provider.GetRequiredService<MainViewModel>().MissedReminders);
        Assert.Null(provider.GetService<IDesktopReminders>());
        Assert.Null(provider.GetService<IMissedReminders>());
    }

    [Fact]
    public async Task AddDesktopReminders_VerpassteErinnerungen_LiestSieUndZeigtDieLeisteDesKopfs()
    {
        await using var provider = BuildProvider();

        var missed = await provider.GetRequiredService<IMissedReminders>().FindAsync(CancellationToken.None);

        Assert.Empty(missed);
        Assert.Same(_notices.Missed, provider.GetRequiredService<MainViewModel>().MissedReminders);
    }
}
