using Huskety.App.Application.Reminders;
using Huskety.App.Tests.Lists;

namespace Huskety.App.Tests.Tasks;

public sealed class ReminderServiceTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    private static async Task<(ListFixture Fixture, Guid TaskId)> CreateAsync()
    {
        var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var task = await fixture.TaskService.AddAsync(list.Id, "Aufgabe", _none);
        return (fixture, task.Id);
    }

    [Fact]
    public async Task SetAsync_FesteZeit_WirdGespeichertUndGelesen()
    {
        var (fixture, id) = await CreateAsync();
        using var _ = fixture;
        var reminder = ReminderDto.At(new DateOnly(2026, 3, 14), new TimeOnly(9, 0));

        await fixture.ReminderService.SetAsync(id, reminder, _none);

        Assert.Equal(reminder, await fixture.ReminderService.GetAsync(id, _none));
    }

    [Fact]
    public async Task SetAsync_ErinnerungOhneFaelligkeit_IstErlaubt()
    {
        var (fixture, id) = await CreateAsync();
        using var _ = fixture;

        await fixture.ReminderService.SetAsync(id, ReminderDto.At(new DateOnly(2026, 3, 14), new TimeOnly(9, 0)), _none);

        Assert.NotNull(await fixture.ReminderService.GetAsync(id, _none));
    }

    [Fact]
    public async Task SetAsync_MinutenVorFaelligkeitOhneTag_WirdAbgewiesen()
    {
        var (fixture, id) = await CreateAsync();
        using var _ = fixture;

        await Assert.ThrowsAsync<ArgumentException>(() => fixture.ReminderService.SetAsync(id, ReminderDto.Before(15), _none));
    }

    [Fact]
    public async Task SetAsync_MinutenVorFaelligkeitMitTagOhneUhrzeit_RechnetVonNeunUhrAus()
    {
        var (fixture, id) = await CreateAsync();
        using var _ = fixture;
        await fixture.TaskService.SetDueAsync(id, new DateOnly(2026, 3, 14), null, _none);

        await fixture.ReminderService.SetAsync(id, ReminderDto.Before(15), _none);

        Assert.Equal(ReminderDto.At(new DateOnly(2026, 3, 14), new TimeOnly(8, 45)), await fixture.ReminderService.GetAsync(id, _none));
    }

    [Fact]
    public async Task SetAsync_MinutenVorFaelligkeitUeberMitternacht_RutschtAufDenVortag()
    {
        var (fixture, id) = await CreateAsync();
        using var _ = fixture;
        await fixture.TaskService.SetDueAsync(id, new DateOnly(2026, 3, 14), new TimeOnly(0, 10), _none);

        await fixture.ReminderService.SetAsync(id, ReminderDto.Before(1440), _none);

        Assert.Equal(ReminderDto.At(new DateOnly(2026, 3, 13), new TimeOnly(0, 10)), await fixture.ReminderService.GetAsync(id, _none));
    }

    [Fact]
    public async Task SetDueAsync_NachDerErinnerung_VerschiebtSieNicht()
    {
        var (fixture, id) = await CreateAsync();
        using var _ = fixture;
        await fixture.TaskService.SetDueAsync(id, new DateOnly(2026, 3, 14), new TimeOnly(10, 0), _none);
        await fixture.ReminderService.SetAsync(id, ReminderDto.Before(30), _none);

        await fixture.TaskService.SetDueAsync(id, new DateOnly(2026, 3, 20), new TimeOnly(18, 0), _none);

        Assert.Equal(ReminderDto.At(new DateOnly(2026, 3, 14), new TimeOnly(9, 30)), await fixture.ReminderService.GetAsync(id, _none));
    }

    [Fact]
    public async Task SetAsync_FesteZeitOhneUhrzeit_WirdAbgewiesen()
    {
        var (fixture, id) = await CreateAsync();
        using var _ = fixture;
        var incomplete = new ReminderDto(new DateOnly(2026, 3, 14), null, null);

        await Assert.ThrowsAsync<ArgumentException>(() => fixture.ReminderService.SetAsync(id, incomplete, _none));
    }

    [Fact]
    public async Task SetAsync_ZweiMal_ErsetztDieErinnerung()
    {
        var (fixture, id) = await CreateAsync();
        using var _ = fixture;
        await fixture.TaskService.SetDueAsync(id, new DateOnly(2026, 3, 14), null, _none);

        await fixture.ReminderService.SetAsync(id, ReminderDto.Before(5), _none);
        fixture.Clock.Advance(TimeSpan.FromMinutes(1));
        await fixture.ReminderService.SetAsync(id, ReminderDto.Before(60), _none);

        Assert.Equal(ReminderDto.At(new DateOnly(2026, 3, 14), new TimeOnly(8, 0)), await fixture.ReminderService.GetAsync(id, _none));
    }

    [Fact]
    public async Task SetAsync_Null_EntferntDieErinnerungUndSpaeterNeuSetzenGehtWieder()
    {
        var (fixture, id) = await CreateAsync();
        using var _ = fixture;
        await fixture.ReminderService.SetAsync(id, ReminderDto.At(new DateOnly(2026, 3, 14), new TimeOnly(9, 0)), _none);

        await fixture.ReminderService.SetAsync(id, null, _none);
        Assert.Null(await fixture.ReminderService.GetAsync(id, _none));
        await fixture.ReminderService.SetAsync(id, ReminderDto.At(new DateOnly(2026, 3, 15), new TimeOnly(8, 0)), _none);

        Assert.Equal(new DateOnly(2026, 3, 15), (await fixture.ReminderService.GetAsync(id, _none))!.Date);
    }

    [Fact]
    public async Task SetDueAsync_FaelligkeitEntfernt_BehaeltErinnerungVorFaelligkeitAlsFestenZeitpunkt()
    {
        var (fixture, id) = await CreateAsync();
        using var _ = fixture;
        await fixture.TaskService.SetDueAsync(id, new DateOnly(2026, 3, 14), null, _none);
        await fixture.ReminderService.SetAsync(id, ReminderDto.Before(15), _none);

        await fixture.TaskService.SetDueAsync(id, null, null, _none);

        Assert.Equal(ReminderDto.At(new DateOnly(2026, 3, 14), new TimeOnly(8, 45)), await fixture.ReminderService.GetAsync(id, _none));
    }

    [Fact]
    public async Task SetDueAsync_FaelligkeitEntfernt_BehaeltFesteErinnerung()
    {
        var (fixture, id) = await CreateAsync();
        using var _ = fixture;
        await fixture.TaskService.SetDueAsync(id, new DateOnly(2026, 3, 14), null, _none);
        var fixed9 = ReminderDto.At(new DateOnly(2026, 3, 10), new TimeOnly(9, 0));
        await fixture.ReminderService.SetAsync(id, fixed9, _none);

        await fixture.TaskService.SetDueAsync(id, null, null, _none);

        Assert.Equal(fixed9, await fixture.ReminderService.GetAsync(id, _none));
    }

    [Fact]
    public async Task SetAsync_UnbekannteAufgabe_WirftKeyNotFound()
    {
        var (fixture, _) = await CreateAsync();
        using var _ = fixture;

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => fixture.ReminderService.SetAsync(Guid.NewGuid(), ReminderDto.Before(5), _none));
    }
}
