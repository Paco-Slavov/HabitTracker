using HabitTracker.Services.Dtos;

namespace HabitTracker.Services;

public interface ICheckInService
{
    /// <summary>Добавя отметка; date = null означава днес.</summary>
    Task<CheckInResult> AddAsync(string userId, int userHabitId, DateOnly? date, string? note);

    /// <summary>Премахва последната отметка за деня; date = null означава днес.</summary>
    Task<CheckInResult> UndoAsync(string userId, int userHabitId, DateOnly? date);
}
