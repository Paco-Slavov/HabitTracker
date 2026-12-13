using HabitTracker.Data;
using HabitTracker.Data.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace HabitTracker.Tests;

/// <summary>Фиксирано време за тестовете (локалната часова зона е UTC).</summary>
public sealed class FakeTimeProvider : TimeProvider
{
    private DateTimeOffset _now;
    public FakeTimeProvider(DateOnly today) => _now = new DateTimeOffset(today.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero);

    public void SetToday(DateOnly today) => _now = new DateTimeOffset(today.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => _now;
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}

/// <summary>SQLite in-memory база с реалните релации и seed данните (Habit Id 1 = Daily x1, Id 3 = Weekly x3).</summary>
public sealed class TestDb : IDisposable
{
    public const string UserA = "user-a";
    public const string UserB = "user-b";

    private readonly SqliteConnection _connection;
    public ApplicationDbContext Db { get; }
    public FakeTimeProvider Time { get; }

    public TestDb(DateOnly today)
    {
        Time = new FakeTimeProvider(today);
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(_connection).Options;
        Db = new ApplicationDbContext(options);
        Db.Database.EnsureCreated();

        Db.Users.Add(new ApplicationUser { Id = UserA, UserName = "a@test.com", Email = "a@test.com" });
        Db.Users.Add(new ApplicationUser { Id = UserB, UserName = "b@test.com", Email = "b@test.com" });
        Db.SaveChanges();
    }

    /// <summary>Добавя в базата навик, който се следи от потребителя, и връща UserHabit.Id.</summary>
    public int Track(string userId, int habitId, DateOnly startedOn)
    {
        var uh = new UserHabit { UserId = userId, HabitId = habitId, StartedOn = startedOn };
        Db.UserHabits.Add(uh);
        Db.SaveChanges();
        return uh.Id;
    }

    public void Dispose()
    {
        Db.Dispose();
        _connection.Dispose();
    }
}
