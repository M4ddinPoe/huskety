using Huskety.Domain.Sync;

namespace Huskety.Domain.Tests;

public sealed class VersionedTests
{
    private static readonly DateTimeOffset _first = new(2026, 12, 24, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset _later = _first.AddMinutes(5);

    [Fact]
    public void Set_NeuerWert_StempeltZeitUndGeraet()
    {
        var field = new Versioned<string>("alt", _first, "a");

        var changed = field.Set("neu", _later, "b");

        Assert.Equal(new Versioned<string>("neu", _later, "b"), changed);
    }

    [Fact]
    public void Set_GleicherWert_BehaeltDenAltenStempel()
    {
        var field = new Versioned<long>(5, _first, "a");

        Assert.Equal(field, field.Set(5, _later, "b"));
    }

    [Fact]
    public void Patch_NurEinFeldGeaendert_UpdatedAtIstDerNeuesteFeldStempel()
    {
        var folder = StoredFolder.Create(Guid.NewGuid(), Guid.NewGuid(), "Ordner", 1, _first, "a");

        folder.Rename("Neu", _later, "b");

        Assert.Equal(_later, folder.UpdatedAt);
        Assert.Equal(_first, folder.SortOrder.ChangedAt);
        Assert.Equal("a", folder.SortOrder.Device);
        Assert.Equal("b", folder.Name.Device);
    }

    [Fact]
    public void MarkDeleted_Aufgabe_SetztLoeschzeitpunktAlsStempelDesLoeschfelds()
    {
        var task = StoredTask.Create(Guid.NewGuid(), Guid.NewGuid(), "Aufgabe", _first, "a");

        task.MarkDeleted(_later, "b");
        task.Restore(_later.AddMinutes(1), "c");

        Assert.False(task.Deleted.Value);
        Assert.Equal(_later.AddMinutes(1), task.Deleted.ChangedAt);
    }
}
