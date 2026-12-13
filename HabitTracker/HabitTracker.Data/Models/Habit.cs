using System.ComponentModel.DataAnnotations;

namespace HabitTracker.Data.Models;

public class Habit
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = null!;

    [MaxLength(1000)]
    public string? Description { get; set; }

    public Frequency Frequency { get; set; } = Frequency.Daily;

    public int TargetPerPeriod { get; set; } = 1;

    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

    public bool IsArchived { get; set; }

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
}
