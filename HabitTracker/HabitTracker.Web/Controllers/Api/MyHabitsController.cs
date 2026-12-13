using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using HabitTracker.Services;
using HabitTracker.Services.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HabitTracker.Web.Controllers.Api;

/// <summary>JSON API за навиците на влезлия потребител. Вход/регистрация: /api/auth/*.</summary>
[ApiController]
[Authorize]
[Route("api/me")]
public class MyHabitsController : ControllerBase
{
    private readonly IUserHabitService _habits;
    private readonly ICheckInService _checkIns;

    public MyHabitsController(IUserHabitService habits, ICheckInService checkIns)
    {
        _habits = habits;
        _checkIns = checkIns;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet("summary")]
    public async Task<ActionResult<SummaryDto>> GetSummary() => await _habits.GetSummaryAsync(UserId);

    [HttpGet("habits")]
    public async Task<ActionResult<IReadOnlyList<UserHabitDto>>> GetHabits() =>
        Ok(await _habits.GetMineAsync(UserId));

    [HttpGet("habits/{id:int}")]
    public async Task<ActionResult<UserHabitDetailsDto>> GetHabit(int id)
    {
        var habit = await _habits.GetDetailsAsync(UserId, id);
        return habit is null ? NotFound() : habit;
    }

    [HttpPost("habits")]
    public async Task<IActionResult> AddHabit(AddHabitRequest request)
    {
        var outcome = await _habits.AddAsync(UserId, request.HabitId);

        switch (outcome.Result)
        {
            case AddHabitResult.HabitNotFound:
                return Problem("Навикът не съществува.", statusCode: StatusCodes.Status404NotFound);
            case AddHabitResult.AlreadyTracked:
                return Problem("Вече следиш този навик.", statusCode: StatusCodes.Status409Conflict);
            default:
                var details = await _habits.GetDetailsAsync(UserId, outcome.UserHabitId!.Value);
                return CreatedAtAction(nameof(GetHabit), new { id = outcome.UserHabitId }, details);
        }
    }

    [HttpDelete("habits/{id:int}")]
    public async Task<IActionResult> RemoveHabit(int id) =>
        await _habits.RemoveAsync(UserId, id) ? NoContent() : NotFound();

    [HttpPost("habits/{id:int}/checkins")]
    public async Task<IActionResult> CheckIn(int id, CheckInRequest? request)
    {
        var result = await _checkIns.AddAsync(UserId, id, request?.Date, request?.Note);
        return await ToResponse(result, id);
    }

    [HttpDelete("habits/{id:int}/checkins")]
    public async Task<IActionResult> UndoCheckIn(int id, [FromQuery] DateOnly? date)
    {
        var result = await _checkIns.UndoAsync(UserId, id, date);
        return await ToResponse(result, id);
    }

    private async Task<IActionResult> ToResponse(CheckInResult result, int userHabitId)
    {
        switch (result)
        {
            case CheckInResult.Success:
                return Ok(await _habits.GetDetailsAsync(UserId, userHabitId));
            case CheckInResult.NotFound:
                return NotFound();
            case CheckInResult.FutureDate:
                return Problem("Не можеш да отмяташ в бъдещето.", statusCode: StatusCodes.Status400BadRequest);
            case CheckInResult.BeforeStart:
                return Problem("Датата е преди началото на проследяването.", statusCode: StatusCodes.Status400BadRequest);
            case CheckInResult.LimitReached:
                return Problem("Вече си отбелязал максимума за този ден.", statusCode: StatusCodes.Status409Conflict);
            case CheckInResult.NothingToUndo:
                return Problem("Няма отметка за тази дата.", statusCode: StatusCodes.Status404NotFound);
            default:
                return Problem(statusCode: StatusCodes.Status500InternalServerError);
        }
    }
}

public class AddHabitRequest
{
    [Range(1, int.MaxValue)]
    public int HabitId { get; set; }
}

public class CheckInRequest
{
    /// <summary>Ако липсва - днес.</summary>
    public DateOnly? Date { get; set; }

    [StringLength(200)]
    public string? Note { get; set; }
}
