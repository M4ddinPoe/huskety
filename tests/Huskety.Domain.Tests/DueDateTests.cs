using Huskety.Domain.Todos;

namespace Huskety.Domain.Tests;

public sealed class DueDateTests
{
    private static readonly DateTimeOffset _t0 = new(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);

    private sealed class ClockStub(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private static TodoTask NewTask() => TodoTask.Create(Guid.NewGuid(), "A", 0, new ClockStub(_t0));

    [Fact]
    public void IsOverdue_OhneFaelligkeit_IstFalse()
    {
        Assert.False(NewTask().IsOverdue(new DateTime(2030, 1, 1)));
    }

    [Fact]
    public void IsOverdue_TagOhneUhrzeit_AmTagSelbstNichtUeberfaellig()
    {
        var task = NewTask().SetDue(new DateOnly(2026, 3, 1), null, _t0);

        Assert.False(task.IsOverdue(new DateTime(2026, 3, 1, 23, 59, 0)));
        Assert.True(task.IsOverdue(new DateTime(2026, 3, 2, 0, 0, 0)));
    }

    [Fact]
    public void IsOverdue_MitUhrzeit_AbDerUhrzeit()
    {
        var task = NewTask().SetDue(new DateOnly(2026, 3, 1), new TimeOnly(9, 0), _t0);

        Assert.False(task.IsOverdue(new DateTime(2026, 3, 1, 8, 59, 0)));
        Assert.True(task.IsOverdue(new DateTime(2026, 3, 1, 9, 0, 0)));
    }

    [Fact]
    public void IsOverdue_ErledigteAufgabe_IstFalse()
    {
        var task = NewTask().SetDue(new DateOnly(2026, 1, 1), null, _t0).SetCompleted(true, _t0);

        Assert.False(task.IsOverdue(new DateTime(2026, 3, 1)));
    }

    [Fact]
    public void Before_NegativeMinuten_WirdAbgewiesen()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ReminderTrigger.Before(-1));
    }
}
