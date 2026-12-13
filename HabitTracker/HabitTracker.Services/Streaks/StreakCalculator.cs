using HabitTracker.Data.Models;

namespace HabitTracker.Services.Streaks;

/// <param name="Current">Текуща серия от изпълнени периоди.</param>
/// <param name="Longest">Най-дълга серия някога.</param>
/// <param name="CompletedPeriods">Изпълнени периоди от началото на проследяването.</param>
/// <param name="ElapsedPeriods">Изминали периоди (текущият се брои само ако вече е изпълнен).</param>
public readonly record struct StreakResult(int Current, int Longest, int CompletedPeriods, int ElapsedPeriods)
{
    public int CompletionRatePercent =>
        ElapsedPeriods == 0 ? 0 : (int)Math.Round(CompletedPeriods * 100.0 / ElapsedPeriods);
}

/// <summary>
/// Чиста логика за серии, без достъп до база. Период = ден (Daily) или седмица пн-нд (Weekly).
/// Периодът е изпълнен, когато отметките в него са >= TargetPerPeriod.
/// Текущият период, който още не е изпълнен, не къса серията - тя се брои до предишния период.
/// </summary>
public static class StreakCalculator
{
    public static DateOnly PeriodStart(Frequency frequency, DateOnly date) =>
        frequency == Frequency.Weekly
            ? date.AddDays(-(((int)date.DayOfWeek + 6) % 7)) // седмицата започва в понеделник
            : date;

    public static int PeriodLengthDays(Frequency frequency) => frequency == Frequency.Weekly ? 7 : 1;

    public static StreakResult Calculate(
        Frequency frequency, int targetPerPeriod, DateOnly startedOn,
        IEnumerable<DateOnly> checkInDates, DateOnly today)
    {
        var target = Math.Max(1, targetPerPeriod);
        var step = PeriodLengthDays(frequency);

        var completed = checkInDates
            .GroupBy(d => PeriodStart(frequency, d))
            .Where(g => g.Count() >= target)
            .Select(g => g.Key)
            .ToHashSet();

        // Най-дълга серия
        var longest = 0;
        var run = 0;
        DateOnly? previous = null;
        foreach (var period in completed.OrderBy(p => p))
        {
            run = previous.HasValue && period == previous.Value.AddDays(step) ? run + 1 : 1;
            longest = Math.Max(longest, run);
            previous = period;
        }

        // Текуща серия: започва от текущия период, ако е изпълнен, иначе от предишния
        var currentPeriod = PeriodStart(frequency, today);
        var lastClosed = completed.Contains(currentPeriod) ? currentPeriod : currentPeriod.AddDays(-step);

        var current = 0;
        for (var cursor = lastClosed; completed.Contains(cursor); cursor = cursor.AddDays(-step))
            current++;

        // Процент изпълнение от началото на проследяването
        var firstPeriod = PeriodStart(frequency, startedOn);
        var elapsed = lastClosed < firstPeriod ? 0 : (lastClosed.DayNumber - firstPeriod.DayNumber) / step + 1;
        var done = completed.Count(p => p >= firstPeriod && p <= lastClosed);

        return new StreakResult(current, longest, done, elapsed);
    }
}
