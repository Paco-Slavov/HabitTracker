using HabitTracker.Data.Models;
using HabitTracker.Services;
using HabitTracker.Services.Dtos;
using Microsoft.EntityFrameworkCore;

namespace HabitTracker.Tests;

public class CheckInServiceTests
{
    private static readonly DateOnly Today = new(2026, 12, 14);

    [Fact]
    public async Task Add_Today_Succeeds()
    {
        using var t = new TestDb(Today);
        var id = t.Track(TestDb.UserA, 1, Today.AddDays(-5));
        var svc = new CheckInService(t.Db, t.Time);

        var result = await svc.AddAsync(TestDb.UserA, id, null, "  готово  ");

        Assert.Equal(CheckInResult.Success, result);
        var saved = await t.Db.CheckIns.SingleAsync();
        Assert.Equal(Today, saved.Date);
        Assert.Equal("готово", saved.Note);
    }

    [Fact]
    public async Task Add_FutureDate_IsRejected()
    {
        using var t = new TestDb(Today);
        var id = t.Track(TestDb.UserA, 1, Today.AddDays(-5));
        var svc = new CheckInService(t.Db, t.Time);

        Assert.Equal(CheckInResult.FutureDate, await svc.AddAsync(TestDb.UserA, id, Today.AddDays(1), null));
        Assert.Empty(t.Db.CheckIns);
    }

    [Fact]
    public async Task Add_BeforeStart_IsRejected()
    {
        using var t = new TestDb(Today);
        var id = t.Track(TestDb.UserA, 1, Today.AddDays(-2));
        var svc = new CheckInService(t.Db, t.Time);

        Assert.Equal(CheckInResult.BeforeStart, await svc.AddAsync(TestDb.UserA, id, Today.AddDays(-3), null));
    }

    [Fact]
    public async Task Add_DailyTargetOne_SecondCheckInSameDayIsRejected()
    {
        using var t = new TestDb(Today);
        var id = t.Track(TestDb.UserA, 1, Today.AddDays(-5));
        var svc = new CheckInService(t.Db, t.Time);

        Assert.Equal(CheckInResult.Success, await svc.AddAsync(TestDb.UserA, id, null, null));
        Assert.Equal(CheckInResult.LimitReached, await svc.AddAsync(TestDb.UserA, id, null, null));
        Assert.Single(t.Db.CheckIns);
    }

    [Fact]
    public async Task Add_DailyTargetTwo_AllowsTwoPerDay()
    {
        using var t = new TestDb(Today);
        t.Db.Habits.Add(new Habit { Id = 100, Name = "Две чаши", Frequency = Frequency.Daily, TargetPerPeriod = 2, CategoryId = 1 });
        t.Db.SaveChanges();
        var id = t.Track(TestDb.UserA, 100, Today.AddDays(-5));
        var svc = new CheckInService(t.Db, t.Time);

        Assert.Equal(CheckInResult.Success, await svc.AddAsync(TestDb.UserA, id, null, null));
        Assert.Equal(CheckInResult.Success, await svc.AddAsync(TestDb.UserA, id, null, null));
        Assert.Equal(CheckInResult.LimitReached, await svc.AddAsync(TestDb.UserA, id, null, null));
    }

    [Fact]
    public async Task Add_Weekly_AllowsOnlyOnePerDay()
    {
        using var t = new TestDb(Today);
        var id = t.Track(TestDb.UserA, 3, Today.AddDays(-5)); // Тренировка, Weekly x3
        var svc = new CheckInService(t.Db, t.Time);

        Assert.Equal(CheckInResult.Success, await svc.AddAsync(TestDb.UserA, id, null, null));
        Assert.Equal(CheckInResult.LimitReached, await svc.AddAsync(TestDb.UserA, id, null, null));
        Assert.Equal(CheckInResult.Success, await svc.AddAsync(TestDb.UserA, id, Today.AddDays(-1), null));
    }

    [Fact]
    public async Task Add_OtherUsersHabit_IsNotFound()
    {
        using var t = new TestDb(Today);
        var id = t.Track(TestDb.UserA, 1, Today.AddDays(-5));
        var svc = new CheckInService(t.Db, t.Time);

        Assert.Equal(CheckInResult.NotFound, await svc.AddAsync(TestDb.UserB, id, null, null));
        Assert.Empty(t.Db.CheckIns);
    }

    [Fact]
    public async Task Undo_RemovesLastCheckInOfTheDay()
    {
        using var t = new TestDb(Today);
        t.Db.Habits.Add(new Habit { Id = 100, Name = "Две чаши", Frequency = Frequency.Daily, TargetPerPeriod = 2, CategoryId = 1 });
        t.Db.SaveChanges();
        var id = t.Track(TestDb.UserA, 100, Today.AddDays(-5));
        var svc = new CheckInService(t.Db, t.Time);
        await svc.AddAsync(TestDb.UserA, id, null, "първа");
        await svc.AddAsync(TestDb.UserA, id, null, "втора");

        Assert.Equal(CheckInResult.Success, await svc.UndoAsync(TestDb.UserA, id, null));

        var left = await t.Db.CheckIns.SingleAsync();
        Assert.Equal("първа", left.Note);
    }

    [Fact]
    public async Task Undo_NothingThatDay_ReturnsNothingToUndo()
    {
        using var t = new TestDb(Today);
        var id = t.Track(TestDb.UserA, 1, Today.AddDays(-5));
        var svc = new CheckInService(t.Db, t.Time);

        Assert.Equal(CheckInResult.NothingToUndo, await svc.UndoAsync(TestDb.UserA, id, null));
    }

    [Fact]
    public async Task Undo_OtherUsersHabit_IsNotFound()
    {
        using var t = new TestDb(Today);
        var id = t.Track(TestDb.UserA, 1, Today.AddDays(-5));
        var svc = new CheckInService(t.Db, t.Time);
        await svc.AddAsync(TestDb.UserA, id, null, null);

        Assert.Equal(CheckInResult.NotFound, await svc.UndoAsync(TestDb.UserB, id, null));
        Assert.Single(t.Db.CheckIns);
    }
}
