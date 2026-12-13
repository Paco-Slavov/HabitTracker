using HabitTracker.Services.Dtos;

namespace HabitTracker.Services;

public interface IHabitService
{
    Task<PagedResult<HabitListItemDto>> GetAllAsync(HabitQuery query);
    Task<HabitDetailsDto?> GetByIdAsync(int id);
}
