using System.Globalization;
using Huskety.App.Application.Reminders;
using Huskety.App.Reminders;

namespace Huskety.App.Tests.Reminders;

/// <summary>Aufbau der Erinnerungsmeldung (US-501c).</summary>
public sealed class ReminderNotificationsTests : IDisposable
{
    private static readonly Guid _taskId = Guid.NewGuid();
    private static readonly Guid _listId = Guid.NewGuid();
    private readonly CultureInfo _previous = CultureInfo.CurrentUICulture;

    public void Dispose() => CultureInfo.CurrentUICulture = _previous;

    [Fact]
    public void For_AufgabeInEinerListe_ZeigtTitelUndListennamen()
    {
        var notification = ReminderNotifications.For(new ReminderNoticeDto(_taskId, _listId, "Anruf", "Arbeit", false));

        Assert.Equal(("Anruf", "Arbeit"), (notification.Title, notification.Text));
        Assert.Equal((_taskId, _listId), (notification.TaskId, notification.ListId));
    }

    [Theory]
    [InlineData("de", "Eingang", "Erledigt")]
    [InlineData("en", "Inbox", "Done")]
    [InlineData("es", "Entrada", "Completada")]
    [InlineData("fr", "Réception", "Terminée")]
    [InlineData("it", "In arrivo", "Completata")]
    [InlineData("da", "Indbakke", "Udført")]
    [InlineData("nb", "Innboks", "Fullført")]
    public void For_AufgabeImEingang_ZeigtDenEingangInDerSpracheDerApp(string language, string inbox, string done)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);

        var notification = ReminderNotifications.For(new ReminderNoticeDto(_taskId, _listId, "Anruf", "Inbox", true));

        Assert.Equal((inbox, done), (notification.Text, notification.DoneAction));
    }

    [Theory]
    [InlineData("de", "Erinnerungen")]
    [InlineData("en", "Reminders")]
    public void ChannelName_JeSprache_HeisstErinnerungen(string language, string name)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);

        Assert.Equal(name, ReminderNotifications.ChannelName);
        Assert.NotEmpty(ReminderNotifications.ChannelDescription);
    }

    [Fact]
    public void ChannelId_IstFest()
    {
        Assert.Equal("reminders", ReminderNotifications.ChannelId);
    }
}
