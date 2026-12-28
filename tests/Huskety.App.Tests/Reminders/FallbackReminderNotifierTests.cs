using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Reminders;
using Huskety.App.Reminders;

namespace Huskety.App.Tests.Reminders;

/// <summary>US-502a: Linux ohne Session-D-Bus oder Benachrichtigungsdienst zeigt die Erinnerung im Fenster.</summary>
public sealed class FallbackReminderNotifierTests
{
    private static readonly ReminderNoticeDto _notice = new(Guid.CreateVersion7(), Guid.CreateVersion7(), "Anruf", "Liste", false);
    private readonly FakeReminderNotifier _system = new();
    private readonly FakeReminderNotifier _window = new();

    [Fact]
    public async Task NotifyAsync_SystemmeldungKlappt_ZeigtNichtsImFenster()
    {
        var notifier = new FallbackReminderNotifier(_system, _window);

        await notifier.NotifyAsync(_notice, CancellationToken.None);

        Assert.Single(_system.Notified);
        Assert.Empty(_window.Notified);
    }

    [Fact]
    public async Task NotifyAsync_SystemmeldungScheitert_ZeigtSieImFenster()
    {
        _system.FailingTitles.Add("Anruf");
        var notifier = new FallbackReminderNotifier(_system, _window);

        await notifier.NotifyAsync(_notice, CancellationToken.None);
        await notifier.NotifyAsync(_notice, CancellationToken.None);

        Assert.Equal(2, _window.Notified.Count);
    }

    [Fact]
    public async Task NotifyAsync_DienstSpaeterDa_NutztWiederDieSystemmeldung()
    {
        _system.FailingTitles.Add("Anruf");
        var notifier = new FallbackReminderNotifier(_system, _window);
        await notifier.NotifyAsync(_notice, CancellationToken.None);

        _system.FailingTitles.Clear();
        await notifier.NotifyAsync(_notice, CancellationToken.None);

        Assert.Single(_system.Notified);
        Assert.Single(_window.Notified);
    }

    [Fact]
    public async Task NotifyAsync_Abgebrochen_ZeigtNichtsImFenster()
    {
        var notifier = new FallbackReminderNotifier(new CancellingNotifier(), _window);
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => notifier.NotifyAsync(_notice, cancellation.Token));

        Assert.Empty(_window.Notified);
    }

    private sealed class CancellingNotifier : IReminderNotifier
    {
        public Task NotifyAsync(ReminderNoticeDto notice, CancellationToken cancellationToken) =>
            Task.FromCanceled(cancellationToken);
    }
}
