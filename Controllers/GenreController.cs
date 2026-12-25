using AspCoreFirstApp.Models;
using AspCoreFirstApp.Services;
using Microsoft.AspNetCore.Mvc;

namespace AspCoreFirstApp.Controllers;

public class GenreController : Controller
{
    private readonly IGenreService _genres;

    public GenreController(IGenreService genres) => _genres = genres;

    public async Task<IActionResult> Index() => View(await _genres.GetAllAsync());

    public IActionResult Create() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Genre genre)
    {
        if (!ModelState.IsValid)
            return View(genre);

        await _genres.CreateAsync(genre);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await _genres.DeleteAsync(id);
        if (!result.Success)
            TempData["Error"] = result.Error;

        return RedirectToAction(nameof(Index));
    }
}
