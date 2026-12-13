using HabitTracker.Data;
using HabitTracker.Data.Models;
using HabitTracker.Services.Dtos;
using HabitTracker.Services.Streaks;
using Microsoft.EntityFrameworkCore;

namespace HabitTracker.Services;

public class UserHabitService : IUserHabitService
{
    private readonly ApplicationDbContext _db;
    private readonly TimeProvider _time;

    public UserHabitService(ApplicationDbContext db, TimeProvider time)
    {
        _db = db;
        _time = time;
    }

    private DateOnly Today => DateOnly.FromDateTime(_time.GetLocalNow().DateTime);

    public async Task<IReadOnlyList<UserHabitDto>> GetMineAsync(string userId)
    {
        var today = Today;

        var habits = await _db.UserHabits.AsNoTracking()
            .Include(u => u.Habit).ThenInclude(h => h.Category)
            .Where(u => u.UserId == userId && u.IsActive)
            .OrderBy(u => u.Habit.Name)
            .ToListAsync();

        var ids = habits.Select(h => h.Id).ToList();
        var dates = await _db.CheckIns.AsNoTracking()
            .Where(c => ids.Contains(c.UserHabitId))
            .Select(c => new { c.UserHabitId, c.Date })
            .ToListAsync();
        var byHabit = dates.ToLookup(d => d.UserHabitId, d => d.Date);

        return habits
            .Select(h => Map<UserHabitDto>(h, byHabit[h.Id].ToList(), today, out _))
            .ToList();
    }

    public async Task<UserHabitDetailsDto?> GetDetailsAsync(string userId, int userHabitId)
    {
        var uh = await _db.UserHabits.AsNoTracking()
            .Include(u => u.Habit).ThenInclude(h => h.Category)
            .FirstOrDefaultAsync(u => u.Id == userHabitId && u.UserId == userId && u.IsActive);
        if (uh is null) return null;

        var checkIns = await _db.CheckIns.AsNoTracking()
            .Where(c => c.UserHabitId == userHabitId)
            .OrderByDescending(c => c.Date).ThenByDescending(c => c.Id)
            .ToListAsync();

        var dto = Map<UserHabitDetailsDto>(uh, checkIns.Select(c => c.Date).ToList(), Today, out var streak);
        dto.TotalCheckIns = checkIns.Count;
        dto.CompletedPeriods = streak.CompletedPeriods;
        dto.ElapsedPeriods = streak.ElapsedPeriods;
        dto.CompletionRatePercent = streak.CompletionRatePercent;
        dto.Recent = checkIns.Take(14)
            .Select(c => new CheckInDto { Id = c.Id, Date = c.Date, Note = c.Note, CreatedOn = c.CreatedOn })
            .ToList();
        return dto;
    }

    public async Task<SummaryDto> GetSummaryAsync(string userId)
    {
        var mine = await GetMineAsync(userId);
        return new SummaryDto
        {
            ActiveHabits = mine.Count,
            CompletedThisPeriod = mine.Count(h => h.CurrentPeriodDone),
            CheckInsToday = mine.Sum(h => h.TodayCount),
            BestCurrentStreak = mine.Select(h => h.CurrentStreak).DefaultIfEmpty(0).Max()
        };
    }

    public async Task<AddHabitOutcome> AddAsync(string userId, int habitId)
    {
        var habitExists = await _db.Habits.AnyAsync(h => h.Id == habitId && !h.IsArchived);
        if (!habitExists) return new AddHabitOutcome(AddHabitResult.HabitNotFound, null);

        var existing = await _db.UserHabits.FirstOrDefaultAsync(u => u.UserId == userId && u.HabitId == habitId);
        if (existing is not null)
        {
            if (existing.IsActive) return new AddHabitOutcome(AddHabitResult.AlreadyTracked, existing.Id);

            // Връщане на спрян навик: историята се пази, броенето за процента тръгва отново от днес
            existing.IsActive = true;
            existing.StartedOn = Today;
            await _db.SaveChangesAsync();
            return new AddHabitOutcome(AddHabitResult.Reactivated, existing.Id);
        }

        var created = new UserHabit { UserId = userId, HabitId = habitId, StartedOn = Today };
        _db.UserHabits.Add(created);
        await _db.SaveChangesAsync();
        return new AddHabitOutcome(AddHabitResult.Added, created.Id);
    }

    public async Task<bool> RemoveAsync(string userId, int userHabitId)
    {
        var uh = await _db.UserHabits.FirstOrDefaultAsync(u => u.Id == userHabitId && u.UserId == userId && u.IsActive);
        if (uh is null) return false;

        uh.IsActive = false; // меко спиране, отметките се пазят
        await _db.SaveChangesAsync();
        return true;
    }

    private static T Map<T>(UserHabit uh, IReadOnlyCollection<DateOnly> dates, DateOnly today, out StreakResult streak)
        where T : UserHabitDto, new()
    {
        var h = uh.Habit;
        streak = StreakCalculator.Calculate(h.Frequency, h.TargetPerPeriod, uh.StartedOn, dates, today);
        var periodStart = StreakCalculator.PeriodStart(h.Frequency, today);

        return new T
        {
            Id = uh.Id,
            HabitId = h.Id,
            Name = h.Name,
            Icon = h.Icon,
            Frequency = h.Frequency,
            TargetPerPeriod = h.TargetPerPeriod,
            CategoryName = h.Category.Name,
            CategoryColor = h.Category.ColorHex,
            StartedOn = uh.StartedOn,
            TodayCount = dates.Count(d => d == today),
            CurrentPeriodCount = dates.Count(d => StreakCalculator.PeriodStart(h.Frequency, d) == periodStart),
            CurrentStreak = streak.Current,
            LongestStreak = streak.Longest
        };
    }
}
