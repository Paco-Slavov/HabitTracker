using Microsoft.AspNetCore.Identity;

namespace HabitTracker.Data.Models;

public class ApplicationUser : IdentityUser
{
    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

    public ICollection<UserHabit> UserHabits { get; set; } = new List<UserHabit>();
}
