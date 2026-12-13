using System.ComponentModel.DataAnnotations;

namespace HabitTracker.Data.Models;

public class HabitCheckIn
{
    public int Id { get; set; }

    public int UserHabitId { get; set; }
    public UserHabit UserHabit { get; set; } = null!;

    public DateOnly Date { get; set; }

    [MaxLength(200)]
    public string? Note { get; set; }

    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
}
