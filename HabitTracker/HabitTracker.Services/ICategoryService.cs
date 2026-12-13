using HabitTracker.Services.Dtos;

namespace HabitTracker.Services;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryDto>> GetAllAsync();
}
