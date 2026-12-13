using HabitTracker.Services;
using Microsoft.AspNetCore.Mvc;

namespace HabitTracker.Web.Controllers;

public class HomeController : Controller
{
    private readonly ICategoryService _categories;
    public HomeController(ICategoryService categories) => _categories = categories;

    public async Task<IActionResult> Index() => View(await _categories.GetAllAsync());

    public IActionResult Error() => Content("Something went wrong. Please try again later.");
}
