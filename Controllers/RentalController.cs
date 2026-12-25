using AspCoreFirstApp.Models;
using AspCoreFirstApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AspCoreFirstApp.Controllers;

[Authorize]
public class RentalController : Controller
{
    private readonly IRentalService _rentals;
    private readonly IMovieService _movies;
    private readonly ICustomerService _customers;
    private readonly UserManager<ApplicationUser> _userManager;

    public RentalController(IRentalService rentals, IMovieService movies, ICustomerService customers,
                            UserManager<ApplicationUser> userManager)
    {
        _rentals = rentals;
        _movies = movies;
        _customers = customers;
        _userManager = userManager;
    }

    // ------------------------------------------------------------------ Utilisateur connecté
    [HttpPost("/Rental/Louer/{movieId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Louer(int movieId)
    {
        var userId = _userManager.GetUserId(User)!;
        var result = await _rentals.RentForUserAsync(movieId, userId);

        if (result.Success)
        {
            TempData["Success"] = "Film loué avec succès.";
            return RedirectToAction(nameof(MesLocations));
        }

        TempData["Error"] = result.Error;
        return RedirectToAction("Details", "Movie", new { id = movieId });
    }

    public async Task<IActionResult> MesLocations() =>
        View(await _rentals.GetMyRentalsAsync(_userManager.GetUserId(User)!));

    public async Task<IActionResult> Details(int id)
    {
        var rental = await _rentals.GetDetailsAsync(
            id, _userManager.GetUserId(User)!, User.IsInRole(AppRoles.Admin));
        return rental == null ? NotFound() : View(rental);
    }

    // ------------------------------------------------------------------ Administrateur

    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Index() => View(await _rentals.GetAllAsync());

    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Create()
    {
        await PopulateListsAsync();
        return View(new Rental());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Create([Bind("MovieId,CustomerId")] Rental rental)
    {
        if (ModelState.IsValid)
        {
            var result = await _rentals.RentAsync(rental.MovieId, rental.CustomerId);
            if (result.Success)
                return RedirectToAction(nameof(Index));

            ModelState.AddModelError(string.Empty, result.Error!);
        }

        await PopulateListsAsync(rental.MovieId, rental.CustomerId);
        return View(rental);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Return(int id)
    {
        var result = await _rentals.ReturnAsync(id);
        if (!result.Success)
            TempData["Error"] = result.Error;

        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateListsAsync(int? movieId = null, int? customerId = null)
    {
        ViewBag.MovieId = new SelectList(await _movies.GetAvailableAsync(),
            nameof(Movie.Id), nameof(Movie.Name), movieId);
        ViewBag.CustomerId = new SelectList(await _customers.GetAllAsync(),
            nameof(Customer.Id), nameof(Customer.Name), customerId);
    }
}
