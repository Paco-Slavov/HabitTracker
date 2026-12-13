using HabitTracker.Data.Models;
using HabitTracker.Services.Streaks;

namespace HabitTracker.Tests;

public class StreakCalculatorTests
{
    // 2026-12-14 е понеделник
    private static readonly DateOnly Monday = new(2026, 12, 14);
    private static readonly DateOnly Start = new(2026, 11, 1);

    private static DateOnly D(int daysFromMonday) => Monday.AddDays(daysFromMonday);

    [Fact]
    public void Daily_NoCheckIns_AllZero()
    {
        var r = StreakCalculator.Calculate(Frequency.Daily, 1, Start, Array.Empty<DateOnly>(), Monday);
        Assert.Equal(0, r.Current);
        Assert.Equal(0, r.Longest);
        Assert.Equal(0, r.CompletedPeriods);
    }

    [Fact]
    public void Daily_ConsecutiveDaysEndingToday_CountsToday()
    {
        var r = StreakCalculator.Calculate(Frequency.Daily, 1, Start, new[] { D(-2), D(-1), D(0) }, Monday);
        Assert.Equal(3, r.Current);
        Assert.Equal(3, r.Longest);
    }

    [Fact]
    public void Daily_TodayNotDoneYet_DoesNotBreakStreak()
    {
        var r = StreakCalculator.Calculate(Frequency.Daily, 1, Start, new[] { D(-3), D(-2), D(-1) }, Monday);
        Assert.Equal(3, r.Current);
    }

    [Fact]
    public void Daily_MissedYesterday_StreakIsZero()
    {
        var r = StreakCalculator.Calculate(Frequency.Daily, 1, Start, new[] { D(-4), D(-3), D(-2) }, Monday);
        Assert.Equal(0, r.Current);
        Assert.Equal(3, r.Longest);
    }

    [Fact]
    public void Daily_GapSplitsRuns_LongestIsBiggestRun()
    {
        var dates = new[] { D(-10), D(-9), D(-8), D(-7), D(-3), D(-2), D(-1), D(0) };
        var r = StreakCalculator.Calculate(Frequency.Daily, 1, Start, dates, Monday);
        Assert.Equal(4, r.Current);
        Assert.Equal(4, r.Longest);

        var shorter = new[] { D(-10), D(-9), D(-8), D(-7), D(-6), D(-2), D(-1), D(0) };
        var r2 = StreakCalculator.Calculate(Frequency.Daily, 1, Start, shorter, Monday);
        Assert.Equal(3, r2.Current);
        Assert.Equal(5, r2.Longest);
    }

    [Fact]
    public void Daily_TargetTwo_NeedsTwoCheckInsPerDay()
    {
        var dates = new[] { D(-2), D(-2), D(-1), D(-1), D(0) }; // днес само една от две
        var r = StreakCalculator.Calculate(Frequency.Daily, 2, Start, dates, Monday);
        Assert.Equal(2, r.Current);
        Assert.Equal(2, r.Longest);
    }

    [Fact]
    public void Daily_DuplicateDatesBelowTarget_DoNotCountAsDone()
    {
        var r = StreakCalculator.Calculate(Frequency.Daily, 3, Start, new[] { D(-1), D(-1) }, Monday);
        Assert.Equal(0, r.Current);
    }

    [Fact]
    public void Weekly_TargetThree_WeekIsDoneAfterThreeDays()
    {
        // Миналата седмица (пн 7.12 - нд 13.12): 3 отметки; тази седмица: 1
        var dates = new[] { D(-7), D(-5), D(-1), D(0) };
        var r = StreakCalculator.Calculate(Frequency.Weekly, 3, Start, dates, Monday);
        Assert.Equal(1, r.Current); // тази седмица още не е изпълнена, но не къса серията
        Assert.Equal(1, r.Longest);
    }

    [Fact]
    public void Weekly_ConsecutiveCompletedWeeks_BuildStreak()
    {
        var dates = new[]
        {
            D(-14), D(-13),          // седмица от 30.11
            D(-7), D(-6),            // седмица от 07.12
            D(0), D(1)               // седмица от 14.12 (днес)
        };
        var r = StreakCalculator.Calculate(Frequency.Weekly, 2, Start, dates, D(1));
        Assert.Equal(3, r.Current);
        Assert.Equal(3, r.Longest);
    }

    [Fact]
    public void Weekly_SkippedWeek_BreaksStreak()
    {
        var dates = new[] { D(-21), D(-20), D(0), D(1) }; // седмицата от 30.11 и 07.12 липсват
        var r = StreakCalculator.Calculate(Frequency.Weekly, 2, Start, dates, D(1));
        Assert.Equal(1, r.Current);
        Assert.Equal(1, r.Longest);
    }

    [Fact]
    public void Weekly_SundayBelongsToThePreviousMonday()
    {
        var sunday = D(-1); // 13.12 е неделя, принадлежи на седмицата от 07.12
        Assert.Equal(new DateOnly(2026, 12, 7), StreakCalculator.PeriodStart(Frequency.Weekly, sunday));
        Assert.Equal(Monday, StreakCalculator.PeriodStart(Frequency.Weekly, Monday));
    }

    [Fact]
    public void CompletionRate_DailyHalfDone()
    {
        var started = D(-3);
        // Изминали дни: -3, -2, -1 (днес не е изпълнен) ; изпълнени: -3 и -1
        var r = StreakCalculator.Calculate(Frequency.Daily, 1, started, new[] { D(-3), D(-1) }, Monday);
        Assert.Equal(3, r.ElapsedPeriods);
        Assert.Equal(2, r.CompletedPeriods);
        Assert.Equal(67, r.CompletionRatePercent);
    }

    [Fact]
    public void CompletionRate_StartedToday_NothingElapsedYet()
    {
        var r = StreakCalculator.Calculate(Frequency.Daily, 1, Monday, Array.Empty<DateOnly>(), Monday);
        Assert.Equal(0, r.ElapsedPeriods);
        Assert.Equal(0, r.CompletionRatePercent);
    }

    [Fact]
    public void CompletionRate_TodayDone_IsIncluded()
    {
        var r = StreakCalculator.Calculate(Frequency.Daily, 1, Monday, new[] { Monday }, Monday);
        Assert.Equal(1, r.ElapsedPeriods);
        Assert.Equal(100, r.CompletionRatePercent);
    }
}
