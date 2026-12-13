using HabitTracker.Data;
using HabitTracker.Data.Models;
using HabitTracker.Services.Dtos;
using Microsoft.EntityFrameworkCore;

namespace HabitTracker.Services;

public class CheckInService : ICheckInService
{
    private readonly ApplicationDbContext _db;
    private readonly TimeProvider _time;

    public CheckInService(ApplicationDbContext db, TimeProvider time)
    {
        _db = db;
        _time = time;
    }

    private DateOnly Today => DateOnly.FromDateTime(_time.GetLocalNow().DateTime);

    public async Task<CheckInResult> AddAsync(string userId, int userHabitId, DateOnly? date, string? note)
    {
        var uh = await _db.UserHabits.Include(u => u.Habit)
            .FirstOrDefaultAsync(u => u.Id == userHabitId && u.UserId == userId && u.IsActive);
        if (uh is null) return CheckInResult.NotFound;

        var day = date ?? Today;
        if (day > Today) return CheckInResult.FutureDate;
        if (day < uh.StartedOn) return CheckInResult.BeforeStart;

        // Daily: до TargetPerPeriod отметки на ден; Weekly: една отметка на ден (целта е брой различни дни)
        var maxPerDay = uh.Habit.Frequency == Frequency.Daily ? Math.Max(1, uh.Habit.TargetPerPeriod) : 1;
        var existing = await _db.CheckIns.CountAsync(c => c.UserHabitId == uh.Id && c.Date == day);
        if (existing >= maxPerDay) return CheckInResult.LimitReached;

        _db.CheckIns.Add(new HabitCheckIn
        {
            UserHabitId = uh.Id,
            Date = day,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim()
        });
        await _db.SaveChangesAsync();
        return CheckInResult.Success;
    }

    public async Task<CheckInResult> UndoAsync(string userId, int userHabitId, DateOnly? date)
    {
        var owns = await _db.UserHabits.AnyAsync(u => u.Id == userHabitId && u.UserId == userId && u.IsActive);
        if (!owns) return CheckInResult.NotFound;

        var day = date ?? Today;
        var last = await _db.CheckIns
            .Where(c => c.UserHabitId == userHabitId && c.Date == day)
            .OrderByDescending(c => c.Id)
            .FirstOrDefaultAsync();
        if (last is null) return CheckInResult.NothingToUndo;

        _db.CheckIns.Remove(last);
        await _db.SaveChangesAsync();
        return CheckInResult.Success;
    }
}
