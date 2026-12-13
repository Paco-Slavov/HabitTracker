using System.ComponentModel.DataAnnotations;

namespace HabitTracker.Data.Models;

public class UserHabit
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = null!;
    public ApplicationUser User { get; set; } = null!;

    public int HabitId { get; set; }
    public Habit Habit { get; set; } = null!;

    /// <summary>Денят, от който потребителят следи навика (използва се за процента изпълнение).</summary>
    public DateOnly StartedOn { get; set; }

    /// <summary>false = потребителят е спрял да следи навика (историята се пази).</summary>
    public bool IsActive { get; set; } = true;

    public ICollection<HabitCheckIn> CheckIns { get; set; } = new List<HabitCheckIn>();
}
