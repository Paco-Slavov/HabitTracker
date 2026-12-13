using HabitTracker.Data;
using HabitTracker.Services.Dtos;
using Microsoft.EntityFrameworkCore;

namespace HabitTracker.Services;

public class HabitService : IHabitService
{
    private readonly ApplicationDbContext _db;
    public HabitService(ApplicationDbContext db) => _db = db;

    public async Task<PagedResult<HabitListItemDto>> GetAllAsync(HabitQuery q)
    {
        var page = Math.Max(1, q.Page);
        var pageSize = Math.Clamp(q.PageSize, 1, 50);

        var query = _db.Habits.AsNoTracking().Where(h => !h.IsArchived);

        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var s = q.Search.Trim();
            query = query.Where(h => h.Name.Contains(s) || (h.Description != null && h.Description.Contains(s)));
        }
        if (q.CategoryId.HasValue) query = query.Where(h => h.CategoryId == q.CategoryId);
        if (q.Frequency.HasValue) query = query.Where(h => h.Frequency == q.Frequency);

        query = q.Sort switch
        {
            "name_desc" => query.OrderByDescending(h => h.Name),
            "newest" => query.OrderByDescending(h => h.CreatedOn).ThenBy(h => h.Name),
            _ => query.OrderBy(h => h.Name)
        };

        var total = await query.CountAsync();
        var items = await query
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(h => new HabitListItemDto
            {
                Id = h.Id, Name = h.Name, Description = h.Description, Icon = h.Icon,
                Frequency = h.Frequency, TargetPerPeriod = h.TargetPerPeriod,
                CategoryName = h.Category.Name, CategoryColor = h.Category.ColorHex
            })
            .ToListAsync();

        return new PagedResult<HabitListItemDto> { Items = items, TotalCount = total, Page = page, PageSize = pageSize };
    }

    public async Task<HabitDetailsDto?> GetByIdAsync(int id)
    {
        var habit = await _db.Habits.AsNoTracking()
            .Where(h => h.Id == id && !h.IsArchived)
            .Select(h => new HabitDetailsDto
            {
                Id = h.Id, Name = h.Name, Description = h.Description, Icon = h.Icon,
                Frequency = h.Frequency, TargetPerPeriod = h.TargetPerPeriod,
                CategoryId = h.CategoryId, CategoryName = h.Category.Name, CategoryColor = h.Category.ColorHex,
                CreatedOn = h.CreatedOn
            })
            .FirstOrDefaultAsync();

        if (habit is null) return null;

        habit.Related = await _db.Habits.AsNoTracking()
            .Where(h => h.CategoryId == habit.CategoryId && h.Id != id && !h.IsArchived)
            .OrderBy(h => h.Name).Take(3)
            .Select(h => new HabitListItemDto
            {
                Id = h.Id, Name = h.Name, Icon = h.Icon, Frequency = h.Frequency,
                TargetPerPeriod = h.TargetPerPeriod,
                CategoryName = h.Category.Name, CategoryColor = h.Category.ColorHex
            })
            .ToListAsync();

        return habit;
    }
}
