using Huskety.Domain.Sync;

namespace Huskety.Domain.Tests;

public sealed class NoteVersionTests
{
    private static readonly DateTimeOffset _first = new(2026, 12, 24, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset _later = _first.AddMinutes(5);
    private static readonly DateTimeOffset _now = _first.AddHours(1);

    private static StoredTask TaskWithNote(string note, string device)
    {
        var task = StoredTask.Placeholder(Guid.NewGuid(), Guid.NewGuid(), _first);
        task.MergeNote(note, _first, device, _now);
        task.TakeKeptVersions();
        return task;
    }

    [Fact]
    public void MergeNote_NeuereNotizEinesAnderenGeraets_HebtDieUeberschriebeneAuf()
    {
        var task = TaskWithNote("Erst", "a");

        task.MergeNote("Zweit", _later, "b", _now);

        var kept = Assert.Single(task.TakeKeptVersions());
        Assert.Equal("Erst", kept.Text);
        Assert.Equal("a", kept.Device);
        Assert.Equal(_first, kept.ChangedAt);
        Assert.Equal(_now, kept.KeptAt);
        Assert.Equal(1, task.NoteVersionCount.Value);
    }

    [Fact]
    public void MergeNote_AeltereNotiz_HebtDieEingehendeAuf()
    {
        var task = TaskWithNote("Neu", "a");

        task.MergeNote("Alt", _first.AddMinutes(-1), "b", _now);

        Assert.Equal("Neu", task.Note.Value);
        Assert.Equal("Alt", Assert.Single(task.TakeKeptVersions()).Text);
    }

    [Fact]
    public void MergeNote_GleicherZeitstempel_GroessereGeraeteIdGewinntUndDieAndereBleibt()
    {
        var task = TaskWithNote("Von a", "a");

        task.MergeNote("Von b", _first, "b", _now);

        Assert.Equal("Von b", task.Note.Value);
        Assert.Equal("Von a", Assert.Single(task.TakeKeptVersions()).Text);
    }

    [Fact]
    public void MergeNote_DasselbeGeraet_HebtNichtsAuf()
    {
        var task = TaskWithNote("Erst", "a");

        task.MergeNote("Zweit", _later, "a", _now);

        Assert.Empty(task.TakeKeptVersions());
        Assert.Equal(0, task.NoteVersionCount.Value);
    }

    [Fact]
    public void MergeNote_GleicherText_HebtNichtsAuf()
    {
        var task = TaskWithNote("Gleich", "a");

        task.MergeNote("Gleich", _later, "b", _now);

        Assert.Empty(task.TakeKeptVersions());
    }

    [Fact]
    public void MergeNote_LeereBisherigeNotiz_HebtNichtsAuf()
    {
        var task = StoredTask.Placeholder(Guid.NewGuid(), Guid.NewGuid(), _first);

        task.MergeNote("Erste", _first, "a", _now);

        Assert.Empty(task.TakeKeptVersions());
    }

    [Fact]
    public void MergeNote_MehrAlsZehnFassungen_ZaehltHoechstensZehn()
    {
        var task = TaskWithNote("Aktuell", "z");

        for (var index = 1; index <= 12; index++)
        {
            task.MergeNote($"Alt {index}", _first.AddSeconds(-index), "a", _now);
        }

        Assert.Equal(NoteVersion.MaxPerTask, task.NoteVersionCount.Value);
    }

    [Fact]
    public void RestoreNote_Fassung_WirdNotizUndBisherigeWirdAufgehoben()
    {
        var task = TaskWithNote("Neu", "a");
        task.MergeNote("Alt", _first.AddMinutes(-1), "b", _now);
        var lost = task.TakeKeptVersions().Single();

        task.RestoreNote(lost, _now.AddMinutes(1), "sitzung");

        Assert.Equal("Alt", task.Note.Value);
        Assert.Equal("sitzung", task.Note.Device);
        Assert.Equal("Neu", Assert.Single(task.TakeKeptVersions()).Text);
        Assert.Equal(1, task.NoteVersionCount.Value);
    }
}
