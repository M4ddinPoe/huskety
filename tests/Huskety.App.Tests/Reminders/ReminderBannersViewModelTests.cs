using Huskety.App.Application.Reminders;
using Huskety.App.Resources;
using Huskety.App.ViewModels.Reminders;

namespace Huskety.App.Tests.Reminders;

/// <summary>US-502a: Leisten "Erinnerung" im Fenster, hoechstens drei untereinander.</summary>
public sealed class ReminderBannersViewModelTests
{
    private readonly List<(Guid ListId, Guid TaskId)> _opened = [];

    private ReminderBannersViewModel Create() => new((listId, taskId) => _opened.Add((listId, taskId)));

    private static ReminderNoticeDto Notice(string title) =>
        new(Guid.CreateVersion7(), Guid.CreateVersion7(), title, "Liste", false);

    [Fact]
    public void Show_VierZugleich_ZeigtDreiUndLaesstEineWarten()
    {
        var banners = Create();

        foreach (var title in new[] { "A", "B", "C", "D" })
        {
            banners.Show(Notice(title));
        }

        Assert.Equal(["A", "B", "C"], banners.Visible.Select(banner => banner.Title));
        Assert.Equal(1, banners.WaitingCount);
        Assert.True(banners.HasAny);
    }

    [Fact]
    public void CloseCommand_EineGeschlossen_RuecktDieWartendeNach()
    {
        var banners = Create();
        foreach (var title in new[] { "A", "B", "C", "D" })
        {
            banners.Show(Notice(title));
        }

        banners.Visible[1].CloseCommand.Execute(null);

        Assert.Equal(["A", "C", "D"], banners.Visible.Select(banner => banner.Title));
        Assert.Equal(0, banners.WaitingCount);
    }

    [Fact]
    public void CloseCommand_LetzteGeschlossen_ZeigtKeineLeisteMehr()
    {
        var banners = Create();
        banners.Show(Notice("A"));
        var changed = new List<string?>();
        banners.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        banners.Visible[0].CloseCommand.Execute(null);

        Assert.False(banners.HasAny);
        Assert.Contains(nameof(ReminderBannersViewModel.HasAny), changed);
    }

    [Fact]
    public void OpenCommand_OeffnetDieAufgabeUndSchliesstDieLeiste()
    {
        var banners = Create();
        var notice = Notice("A");
        banners.Show(notice);

        banners.Visible[0].OpenCommand.Execute(null);

        Assert.Equal([(notice.ListId, notice.TaskId)], _opened);
        Assert.Empty(banners.Visible);
    }

    [Fact]
    public void OpenCommand_Doppelklick_OeffnetDieAufgabeEinmal()
    {
        var banners = Create();
        banners.Show(Notice("A"));
        var banner = banners.Visible[0];

        banner.OpenCommand.Execute(null);
        banner.OpenCommand.Execute(null);

        Assert.Single(_opened);
    }

    [Fact]
    public void Show_GleicheAufgabeZweimal_ZeigtSieEinmal()
    {
        var banners = Create();
        var notice = Notice("A");

        banners.Show(notice);
        banners.Show(notice with { Title = "A neu" });

        Assert.Single(banners.Visible);
        Assert.Equal("A neu", banners.Visible[0].Title);
    }

    [Fact]
    public void Show_GleicheAufgabeWartend_ErsetztDieWartende()
    {
        var banners = Create();
        var others = Enumerable.Range(0, ReminderBannersViewModel.MaxVisible).Select(i => Notice($"X{i}")).ToList();
        others.ForEach(banners.Show);
        var waiting = Notice("W");

        banners.Show(waiting);
        banners.Show(waiting with { Title = "W neu" });
        banners.Visible[0].CloseCommand.Execute(null);

        Assert.Equal(1, banners.Visible.Count(banner => banner.TaskId == waiting.TaskId));
        Assert.Equal("W neu", banners.Visible.Single(banner => banner.TaskId == waiting.TaskId).Title);
    }

    [Fact]
    public void ListName_Eingang_HeisstWieDerEingangDerApp()
    {
        var banners = Create();

        banners.Show(new ReminderNoticeDto(Guid.CreateVersion7(), Guid.CreateVersion7(), "A", "inbox", true));

        Assert.Equal(Strings.Inbox, banners.Visible[0].ListName);
    }
}
