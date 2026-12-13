using HabitTracker.Data;
using HabitTracker.Services.Dtos;
using Microsoft.EntityFrameworkCore;

namespace HabitTracker.Services;

public class CategoryService : ICategoryService
{
    private readonly ApplicationDbContext _db;
    public CategoryService(ApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<CategoryDto>> GetAllAsync() =>
        await _db.Categories.AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto
            {
                Id = c.Id,
                Name = c.Name,
                ColorHex = c.ColorHex,
                HabitsCount = c.Habits.Count(h => !h.IsArchived)
            })
            .ToListAsync();
}
