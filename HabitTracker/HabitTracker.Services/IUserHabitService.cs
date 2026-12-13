using HabitTracker.Services.Dtos;

namespace HabitTracker.Services;

public interface IUserHabitService
{
    Task<IReadOnlyList<UserHabitDto>> GetMineAsync(string userId);
    Task<UserHabitDetailsDto?> GetDetailsAsync(string userId, int userHabitId);
    Task<SummaryDto> GetSummaryAsync(string userId);
    Task<AddHabitOutcome> AddAsync(string userId, int habitId);
    Task<bool> RemoveAsync(string userId, int userHabitId);
}
