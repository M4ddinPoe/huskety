using Huskety.Domain.Todos;

namespace Huskety.Domain.Tests;

public sealed class TodoEntityTests
{
    private sealed class ClockStub(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private static readonly DateTimeOffset _t0 = new(2026, 1, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void InboxIdFor_GleicherNutzer_ErgibtGleicheKennungAufJedemGeraet()
    {
        var user = Guid.NewGuid();

        var first = TodoList.InboxIdFor(user);
        var second = TodoList.CreateInbox(user, new ClockStub(_t0));

        Assert.Equal(first, second.Id);
        Assert.NotEqual(first, TodoList.InboxIdFor(Guid.NewGuid()));
        Assert.False(second.IsInbox);
        Assert.True(TodoList.CreateInbox(LocalUser.Id, new ClockStub(_t0)).IsInbox);
    }

    [Fact]
    public void Create_ZweiAufgaben_HabenVerschiedeneKennungen()
    {
        var time = new ClockStub(_t0);

        var first = TodoTask.Create(Guid.NewGuid(), "A", 0, time);
        var second = TodoTask.Create(Guid.NewGuid(), "A", 0, time);

        Assert.NotEqual(Guid.Empty, first.Id);
        Assert.NotEqual(first.Id, second.Id);
    }

    [Fact]
    public void Create_NeueAufgabe_StempeltAlleFelderMitErstellzeit()
    {
        var task = TodoTask.Create(Guid.NewGuid(), "A", 0, new ClockStub(_t0));

        Assert.Equal(_t0, task.Title.UpdatedAt);
        Assert.Equal(_t0, task.DueDate.UpdatedAt);
        Assert.Equal(_t0, task.DueTime.UpdatedAt);
        Assert.Equal(_t0, task.Repeat.UpdatedAt);
        Assert.False(task.Deleted.Value);
    }

    [Fact]
    public void Rename_EinFeldGeaendert_StempeltNurDiesesFeld()
    {
        var task = TodoTask.Create(Guid.NewGuid(), "A", 0, new ClockStub(_t0));
        var later = _t0.AddMinutes(5);

        var renamed = task.Rename("B", later);

        Assert.Equal("B", renamed.Title.Value);
        Assert.Equal(later, renamed.Title.UpdatedAt);
        Assert.Equal(_t0, renamed.Completed.UpdatedAt);
        Assert.Equal(_t0, renamed.DueDate.UpdatedAt);
    }

    [Fact]
    public void SetDue_NurUhrzeitGeaendert_StempeltNurDieUhrzeit()
    {
        var day = new DateOnly(2026, 3, 14);
        var task = TodoTask.Create(Guid.NewGuid(), "A", 0, new ClockStub(_t0)).SetDue(day, null, _t0.AddMinutes(1));
        var later = _t0.AddMinutes(5);

        var changed = task.SetDue(day, new TimeOnly(9, 0), later);

        Assert.Equal(_t0.AddMinutes(1), changed.DueDate.UpdatedAt);
        Assert.Equal(later, changed.DueTime.UpdatedAt);
        Assert.Equal(new TimeOnly(9, 0), changed.DueTime.Value);
    }

    [Fact]
    public void SetDue_OhneTagMitUhrzeit_VerwirftDieUhrzeit()
    {
        var task = TodoTask.Create(Guid.NewGuid(), "A", 0, new ClockStub(_t0));

        var changed = task.SetDue(null, new TimeOnly(9, 0), _t0.AddMinutes(1));

        Assert.Null(changed.DueDate.Value);
        Assert.Null(changed.DueTime.Value);
    }

    [Fact]
    public void Reschedule_GeloeschteErinnerung_WirdWiederhergestellt()
    {
        var reminder = Reminder.Create(Guid.NewGuid(), ReminderTrigger.Before(5), new ClockStub(_t0))
            .MarkDeleted(_t0.AddMinutes(1));

        var changed = reminder.Reschedule(ReminderTrigger.Before(10), _t0.AddMinutes(2));

        Assert.False(changed.Deleted.Value);
        Assert.Equal(10, changed.Trigger.Value.MinutesBefore);
    }

    [Fact]
    public void MarkDeleted_Aufgabe_BleibtErhaltenAberMarkiert()
    {
        var task = TodoTask.Create(Guid.NewGuid(), "A", 0, new ClockStub(_t0));
        var later = _t0.AddMinutes(1);

        var deleted = task.MarkDeleted(later);

        Assert.Equal(task.Id, deleted.Id);
        Assert.True(deleted.Deleted.Value);
        Assert.Equal(later, deleted.Deleted.UpdatedAt);
    }

    [Fact]
    public void Recolor_Liste_StempeltNurDieFarbe()
    {
        var list = TodoList.Create("A", 0, "#2E9E6A", "House", new ClockStub(_t0));
        var later = _t0.AddMinutes(2);

        var recolored = list.Recolor("#3B7DD8", later);

        Assert.Equal(("#3B7DD8", later), (recolored.Color.Value, recolored.Color.UpdatedAt));
        Assert.Equal(_t0, recolored.Icon.UpdatedAt);
        Assert.Equal(_t0, recolored.Title.UpdatedAt);
    }

    [Fact]
    public void ChangeIcon_Liste_StempeltNurDasSymbol()
    {
        var list = TodoList.Create("A", 0, "#2E9E6A", "House", new ClockStub(_t0));
        var later = _t0.AddMinutes(2);

        var changed = list.ChangeIcon("Star", later);

        Assert.Equal(("Star", later), (changed.Icon.Value, changed.Icon.UpdatedAt));
        Assert.Equal(_t0, changed.Color.UpdatedAt);
    }

    [Fact]
    public void Create_NeueAufgabe_HatKeineWiederholung()
    {
        var task = TodoTask.Create(Guid.NewGuid(), "A", 0, new ClockStub(_t0));

        Assert.False(task.Repeat.Value.IsRecurring);
    }
}
