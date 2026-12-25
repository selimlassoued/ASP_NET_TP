using AspCoreFirstApp.Models;
using AspCoreFirstApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AspCoreFirstApp.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class GenreController : Controller
{
    private readonly IGenreService _genres;

    public GenreController(IGenreService genres) => _genres = genres;

    [AllowAnonymous]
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

    public async Task<IActionResult> Edit(Guid id)
    {
        var genre = await _genres.GetByIdAsync(id);
        return genre == null ? NotFound() : View(genre);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, [Bind("Id,Name")] Genre input)
    {
        if (id != input.Id) return NotFound();
        if (!ModelState.IsValid) return View(input);

        return await _genres.UpdateAsync(id, input.Name)
            ? RedirectToAction(nameof(Index))
            : NotFound();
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
