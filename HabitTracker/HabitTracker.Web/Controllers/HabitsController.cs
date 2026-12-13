using HabitTracker.Data.Models;
using HabitTracker.Services;
using HabitTracker.Services.Dtos;
using HabitTracker.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace HabitTracker.Web.Controllers;

public class HabitsController : Controller
{
    private readonly IHabitService _habits;
    private readonly ICategoryService _categories;

    public HabitsController(IHabitService habits, ICategoryService categories)
    {
        _habits = habits;
        _categories = categories;
    }

    public async Task<IActionResult> Index(string? search, int? categoryId, Frequency? frequency, string? sort, int page = 1)
    {
        var result = await _habits.GetAllAsync(new HabitQuery
        {
            Search = search, CategoryId = categoryId, Frequency = frequency, Sort = sort, Page = page
        });

        return View(new HabitsIndexViewModel
        {
            Habits = result,
            Categories = await _categories.GetAllAsync(),
            Search = search, CategoryId = categoryId, Frequency = frequency, Sort = sort
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var habit = await _habits.GetByIdAsync(id);
        return habit is null ? NotFound() : View(habit);
    }
}
