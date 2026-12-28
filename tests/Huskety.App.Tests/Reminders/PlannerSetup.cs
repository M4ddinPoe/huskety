using Huskety.App.Application.Reminders;
using Huskety.App.Tests.Lists;

namespace Huskety.App.Tests.Reminders;

/// <summary>Gemeinsame Bausteine der Tests fuer den Erinnerungsplan.</summary>
internal static class PlannerSetup
{
    private static readonly CancellationToken _none = CancellationToken.None;

    public static ReminderPlanner Create(ListFixture fixture) => new(fixture.Tasks, fixture.Lists, fixture.Clock);

    /// <summary>Legt eine Aufgabe mit Erinnerung zur Wanduhrzeit <paramref name="local"/> an.</summary>
    public static async Task<Guid> AddAsync(ListFixture fixture, Guid listId, string title, DateTime local)
    {
        var task = await fixture.TaskService.AddAsync(listId, title, _none);
        var reminder = ReminderDto.At(DateOnly.FromDateTime(local), TimeOnly.FromDateTime(local));
        await fixture.ReminderService.SetAsync(task.Id, reminder, _none);
        return task.Id;
    }

    /// <summary>Wie Europa/Berlin: UTC+1, Sommerzeit vom letzten Sonntag im Maerz 02:00 bis zum letzten Sonntag im Oktober 03:00.</summary>
    public static TimeZoneInfo CentralEurope()
    {
        var rule = TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(
            new DateTime(2026, 1, 1),
            new DateTime(2026, 12, 31),
            TimeSpan.FromHours(1),
            TimeZoneInfo.TransitionTime.CreateFloatingDateRule(new DateTime(1, 1, 1, 2, 0, 0), 3, 5, DayOfWeek.Sunday),
            TimeZoneInfo.TransitionTime.CreateFloatingDateRule(new DateTime(1, 1, 1, 3, 0, 0), 10, 5, DayOfWeek.Sunday));
        return TimeZoneInfo.CreateCustomTimeZone("Test/CentralEurope", TimeSpan.FromHours(1), "Test", "Test", "Test", [rule]);
    }

    /// <summary>Feste Zeitzone ohne Zeitumstellung.</summary>
    public static TimeZoneInfo Fixed(int hours) =>
        TimeZoneInfo.CreateCustomTimeZone($"Test/Fixed{hours}", TimeSpan.FromHours(hours), "Test", "Test");
}
