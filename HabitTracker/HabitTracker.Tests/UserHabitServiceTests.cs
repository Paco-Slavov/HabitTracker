using HabitTracker.Services;
using HabitTracker.Services.Dtos;

namespace HabitTracker.Tests;

public class UserHabitServiceTests
{
    private static readonly DateOnly Today = new(2026, 12, 14);

    [Fact]
    public async Task Add_NewHabit_StartsToday()
    {
        using var t = new TestDb(Today);
        var svc = new UserHabitService(t.Db, t.Time);

        var outcome = await svc.AddAsync(TestDb.UserA, 1);

        Assert.Equal(AddHabitResult.Added, outcome.Result);
        var details = await svc.GetDetailsAsync(TestDb.UserA, outcome.UserHabitId!.Value);
        Assert.NotNull(details);
        Assert.Equal(Today, details!.StartedOn);
        Assert.Equal("Пий 2 литра вода", details.Name);
    }

    [Fact]
    public async Task Add_Twice_ReturnsAlreadyTracked()
    {
        using var t = new TestDb(Today);
        var svc = new UserHabitService(t.Db, t.Time);
        await svc.AddAsync(TestDb.UserA, 1);

        var second = await svc.AddAsync(TestDb.UserA, 1);

        Assert.Equal(AddHabitResult.AlreadyTracked, second.Result);
        Assert.Single(await svc.GetMineAsync(TestDb.UserA));
    }

    [Fact]
    public async Task Add_UnknownHabit_ReturnsHabitNotFound()
    {
        using var t = new TestDb(Today);
        var svc = new UserHabitService(t.Db, t.Time);

        Assert.Equal(AddHabitResult.HabitNotFound, (await svc.AddAsync(TestDb.UserA, 9999)).Result);
    }

    [Fact]
    public async Task Remove_Then_Add_ReactivatesAndKeepsHistory()
    {
        using var t = new TestDb(Today);
        var users = new UserHabitService(t.Db, t.Time);
        var checkIns = new CheckInService(t.Db, t.Time);
        var id = (await users.AddAsync(TestDb.UserA, 1)).UserHabitId!.Value;
        await checkIns.AddAsync(TestDb.UserA, id, null, null);

        Assert.True(await users.RemoveAsync(TestDb.UserA, id));
        Assert.Empty(await users.GetMineAsync(TestDb.UserA));

        t.Time.SetToday(Today.AddDays(3));
        var again = await users.AddAsync(TestDb.UserA, 1);

        Assert.Equal(AddHabitResult.Reactivated, again.Result);
        Assert.Equal(id, again.UserHabitId);
        var details = await users.GetDetailsAsync(TestDb.UserA, id);
        Assert.Equal(Today.AddDays(3), details!.StartedOn);
        Assert.Equal(1, details.TotalCheckIns);
    }

    [Fact]
    public async Task Remove_OtherUsersHabit_ReturnsFalse()
    {
        using var t = new TestDb(Today);
        var svc = new UserHabitService(t.Db, t.Time);
        var id = (await svc.AddAsync(TestDb.UserA, 1)).UserHabitId!.Value;

        Assert.False(await svc.RemoveAsync(TestDb.UserB, id));
        Assert.Single(await svc.GetMineAsync(TestDb.UserA));
    }

    [Fact]
    public async Task GetDetails_OtherUser_ReturnsNull()
    {
        using var t = new TestDb(Today);
        var svc = new UserHabitService(t.Db, t.Time);
        var id = (await svc.AddAsync(TestDb.UserA, 1)).UserHabitId!.Value;

        Assert.Null(await svc.GetDetailsAsync(TestDb.UserB, id));
    }

    [Fact]
    public async Task GetMine_ReturnsOnlyOwnHabits_WithStreaks()
    {
        using var t = new TestDb(Today);
        var id = t.Track(TestDb.UserA, 1, Today.AddDays(-5));
        t.Track(TestDb.UserB, 2, Today.AddDays(-5));
        var checkIns = new CheckInService(t.Db, t.Time);
        foreach (var offset in new[] { -3, -2, -1, 0 })
            await checkIns.AddAsync(TestDb.UserA, id, Today.AddDays(offset), null);

        var svc = new UserHabitService(t.Db, t.Time);
        var mine = await svc.GetMineAsync(TestDb.UserA);

        var habit = Assert.Single(mine);
        Assert.Equal(4, habit.CurrentStreak);
        Assert.Equal(4, habit.LongestStreak);
        Assert.Equal(1, habit.TodayCount);
        Assert.True(habit.CurrentPeriodDone);
    }

    [Fact]
    public async Task GetDetails_ComputesCompletionRate()
    {
        using var t = new TestDb(Today);
        var id = t.Track(TestDb.UserA, 1, Today.AddDays(-3));
        var checkIns = new CheckInService(t.Db, t.Time);
        await checkIns.AddAsync(TestDb.UserA, id, Today.AddDays(-3), null);
        await checkIns.AddAsync(TestDb.UserA, id, Today.AddDays(-1), null);

        var details = await new UserHabitService(t.Db, t.Time).GetDetailsAsync(TestDb.UserA, id);

        Assert.Equal(3, details!.ElapsedPeriods);
        Assert.Equal(2, details.CompletedPeriods);
        Assert.Equal(67, details.CompletionRatePercent);
        Assert.Equal(2, details.TotalCheckIns);
        Assert.Equal(Today.AddDays(-1), details.Recent[0].Date);
    }

    [Fact]
    public async Task GetSummary_AggregatesAcrossHabits()
    {
        using var t = new TestDb(Today);
        var daily = t.Track(TestDb.UserA, 1, Today.AddDays(-5));
        t.Track(TestDb.UserA, 2, Today.AddDays(-5));
        var checkIns = new CheckInService(t.Db, t.Time);
        await checkIns.AddAsync(TestDb.UserA, daily, Today.AddDays(-1), null);
        await checkIns.AddAsync(TestDb.UserA, daily, null, null);

        var summary = await new UserHabitService(t.Db, t.Time).GetSummaryAsync(TestDb.UserA);

        Assert.Equal(2, summary.ActiveHabits);
        Assert.Equal(1, summary.CompletedThisPeriod);
        Assert.Equal(1, summary.CheckInsToday);
        Assert.Equal(2, summary.BestCurrentStreak);
    }

    [Fact]
    public async Task GetSummary_NoHabits_IsAllZero()
    {
        using var t = new TestDb(Today);
        var summary = await new UserHabitService(t.Db, t.Time).GetSummaryAsync(TestDb.UserA);

        Assert.Equal(0, summary.ActiveHabits);
        Assert.Equal(0, summary.BestCurrentStreak);
    }
}
