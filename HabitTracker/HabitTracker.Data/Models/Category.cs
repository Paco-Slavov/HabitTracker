using System.ComponentModel.DataAnnotations;

namespace HabitTracker.Data.Models;

public class Category
{
    public int Id { get; set; }

    [Required, MaxLength(50)]
    public string Name { get; set; } = null!;

    [MaxLength(200)]
    public string? Description { get; set; }

    [MaxLength(7)]
    public string ColorHex { get; set; } = "#6c757d";

    // One-to-many: една категория има много навици
    public ICollection<Habit> Habits { get; set; } = new List<Habit>();
}
