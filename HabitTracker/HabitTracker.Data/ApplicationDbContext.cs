using HabitTracker.Data.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace HabitTracker.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Habit> Habits => Set<Habit>();
    public DbSet<UserHabit> UserHabits => Set<UserHabit>();
    public DbSet<HabitCheckIn> CheckIns => Set<HabitCheckIn>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b); // нужно за Identity таблиците

        b.Entity<UserHabit>(e =>
        {
            e.HasOne(u => u.User)
                .WithMany(u => u.UserHabits)
                .HasForeignKey(u => u.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Каталожният навик не може да се изтрие, докато някой го следи
            e.HasOne(u => u.Habit)
                .WithMany()
                .HasForeignKey(u => u.HabitId)
                .OnDelete(DeleteBehavior.Restrict);

            // Един потребител следи даден навик най-много веднъж
            e.HasIndex(u => new { u.UserId, u.HabitId }).IsUnique();
        });

        b.Entity<HabitCheckIn>(e =>
        {
            e.HasOne(c => c.UserHabit)
                .WithMany(u => u.CheckIns)
                .HasForeignKey(c => c.UserHabitId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(c => new { c.UserHabitId, c.Date });
        });

        b.Entity<Habit>()
            .HasOne(h => h.Category)
            .WithMany(c => c.Habits)
            .HasForeignKey(h => h.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<Habit>().HasIndex(h => h.Name);

        // Seed данни (фиксирани стойности, за да са стабилни миграциите)
        var seedDate = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        b.Entity<Category>().HasData(
            new Category { Id = 1, Name = "Здраве", Description = "Тяло, сън и хранене", ColorHex = "#198754" },
            new Category { Id = 2, Name = "Учене", Description = "Знания и умения", ColorHex = "#0d6efd" },
            new Category { Id = 3, Name = "Фокус", Description = "Продуктивност и ментално здраве", ColorHex = "#6f42c1" },
            new Category { Id = 4, Name = "Финанси", Description = "Бюджет и спестявания", ColorHex = "#fd7e14" });

        b.Entity<Habit>().HasData(
            new Habit { Id = 1, Name = "Пий 2 литра вода", Description = "Дръж бутилка на бюрото и я допълвай през деня.", Icon = "💧", Frequency = Frequency.Daily, TargetPerPeriod = 1, CategoryId = 1, CreatedOn = seedDate },
            new Habit { Id = 2, Name = "30 минути разходка", Description = "Бърза разходка навън, за предпочитане на дневна светлина.", Icon = "🚶", Frequency = Frequency.Daily, TargetPerPeriod = 1, CategoryId = 1, CreatedOn = seedDate },
            new Habit { Id = 3, Name = "Тренировка", Description = "Фитнес, бягане или домашна тренировка.", Icon = "🏋️", Frequency = Frequency.Weekly, TargetPerPeriod = 3, CategoryId = 1, CreatedOn = seedDate },
            new Habit { Id = 4, Name = "Лягане преди 23:00", Description = "Редовният сън подобрява всичко останало.", Icon = "😴", Frequency = Frequency.Daily, TargetPerPeriod = 1, CategoryId = 1, CreatedOn = seedDate },
            new Habit { Id = 5, Name = "Четене 20 страници", Description = "Книга, а не телефон преди сън.", Icon = "📚", Frequency = Frequency.Daily, TargetPerPeriod = 1, CategoryId = 2, CreatedOn = seedDate },
            new Habit { Id = 6, Name = "Практика по C#", Description = "Една задача или kata всеки ден.", Icon = "💻", Frequency = Frequency.Daily, TargetPerPeriod = 1, CategoryId = 2, CreatedOn = seedDate },
            new Habit { Id = 7, Name = "Английски урок", Description = "Подкаст, речник или разговор.", Icon = "🗣️", Frequency = Frequency.Weekly, TargetPerPeriod = 4, CategoryId = 2, CreatedOn = seedDate },
            new Habit { Id = 8, Name = "Медитация 10 мин", Description = "Дишане и тишина, без телефон.", Icon = "🧘", Frequency = Frequency.Daily, TargetPerPeriod = 1, CategoryId = 3, CreatedOn = seedDate },
            new Habit { Id = 9, Name = "Планиране на деня", Description = "Три главни задачи за деня, записани сутрин.", Icon = "🗓️", Frequency = Frequency.Daily, TargetPerPeriod = 1, CategoryId = 3, CreatedOn = seedDate },
            new Habit { Id = 10, Name = "Преглед на разходите", Description = "Седмичен преглед на похарченото.", Icon = "💶", Frequency = Frequency.Weekly, TargetPerPeriod = 1, CategoryId = 4, CreatedOn = seedDate });
    }
}
