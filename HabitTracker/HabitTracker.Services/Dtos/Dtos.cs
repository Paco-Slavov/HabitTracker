using HabitTracker.Data.Models;

namespace HabitTracker.Services.Dtos;

public class HabitQuery
{
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public Frequency? Frequency { get; set; }
    public string? Sort { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 6;
}

public class HabitListItemDto
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public string Icon { get; set; } = null!;
    public Frequency Frequency { get; set; }
    public int TargetPerPeriod { get; set; }
    public string CategoryName { get; set; } = null!;
    public string CategoryColor { get; set; } = null!;
}

public class HabitDetailsDto : HabitListItemDto
{
    public int CategoryId { get; set; }
    public DateTime CreatedOn { get; set; }
    public IReadOnlyList<HabitListItemDto> Related { get; set; } = Array.Empty<HabitListItemDto>();
}

public class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; set; } = Array.Empty<T>();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}

public class CategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string ColorHex { get; set; } = null!;
    public int HabitsCount { get; set; }
}

// ---- Етап 2: навици на потребителя, отметки и серии ----

public class UserHabitDto
{
    public int Id { get; set; }
    public int HabitId { get; set; }
    public string Name { get; set; } = null!;
    public string Icon { get; set; } = null!;
    public Frequency Frequency { get; set; }
    public int TargetPerPeriod { get; set; }
    public string CategoryName { get; set; } = null!;
    public string CategoryColor { get; set; } = null!;
    public DateOnly StartedOn { get; set; }

    /// <summary>Отметки за днешния ден.</summary>
    public int TodayCount { get; set; }
    /// <summary>Отметки в текущия период (днес за Daily, текущата седмица пн-нд за Weekly).</summary>
    public int CurrentPeriodCount { get; set; }
    public bool CurrentPeriodDone => CurrentPeriodCount >= TargetPerPeriod;

    public int CurrentStreak { get; set; }
    public int LongestStreak { get; set; }
}

public class UserHabitDetailsDto : UserHabitDto
{
    public int TotalCheckIns { get; set; }
    public int CompletedPeriods { get; set; }
    public int ElapsedPeriods { get; set; }
    public int CompletionRatePercent { get; set; }
    public IReadOnlyList<CheckInDto> Recent { get; set; } = Array.Empty<CheckInDto>();
}

public class CheckInDto
{
    public int Id { get; set; }
    public DateOnly Date { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedOn { get; set; }
}

public class SummaryDto
{
    public int ActiveHabits { get; set; }
    public int CompletedThisPeriod { get; set; }
    public int CheckInsToday { get; set; }
    public int BestCurrentStreak { get; set; }
}

public enum AddHabitResult { Added, Reactivated, AlreadyTracked, HabitNotFound }

public record AddHabitOutcome(AddHabitResult Result, int? UserHabitId);

public enum CheckInResult { Success, NotFound, FutureDate, BeforeStart, LimitReached, NothingToUndo }
