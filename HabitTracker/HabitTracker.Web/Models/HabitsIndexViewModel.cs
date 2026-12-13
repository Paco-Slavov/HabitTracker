using HabitTracker.Data.Models;
using HabitTracker.Services.Dtos;

namespace HabitTracker.Web.Models;

public class HabitsIndexViewModel
{
    public PagedResult<HabitListItemDto> Habits { get; set; } = null!;
    public IReadOnlyList<CategoryDto> Categories { get; set; } = Array.Empty<CategoryDto>();
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public Frequency? Frequency { get; set; }
    public string? Sort { get; set; }
}
