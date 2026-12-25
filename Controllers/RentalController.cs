using AspCoreFirstApp.Data;
using AspCoreFirstApp.Models;
using AspCoreFirstApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Controllers;

// Liste des locations. Les écritures sur les deux bases passent par RentalService.
public class RentalController : Controller
{
    private readonly ApplicationDbContext _catalog;
    private readonly RentalDbContext _rental;
    private readonly RentalService _rentalService;

    public RentalController(ApplicationDbContext catalog, RentalDbContext rental, RentalService rentalService)
    {
        _catalog = catalog;
        _rental = rental;
        _rentalService = rentalService;
    }

    public async Task<IActionResult> Index()
    {
        var rentals = await _rental.Rentals.AsNoTracking()
                                   .Include(r => r.Customer)
                                   .OrderByDescending(r => r.RentedAt)
                                   .ToListAsync();

        // Pas de Include(r => r.Movie) possible : Movie n'appartient pas à ce contexte.
        // On récupère les titres dans le catalogue puis on "joint" en mémoire.
        var movieIds = rentals.Select(r => r.MovieId).Distinct().ToList();
        ViewBag.MovieNames = await _catalog.Movies.AsNoTracking()
                                           .Where(m => movieIds.Contains(m.Id))
                                           .ToDictionaryAsync(m => m.Id, m => m.Name);
        return View(rentals);
    }

    public async Task<IActionResult> Create()
    {
        await PopulateListsAsync();
        return View(new Rental());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("MovieId,CustomerId")] Rental rental)
    {
        if (ModelState.IsValid)
        {
            var result = await _rentalService.RentAsync(rental.MovieId, rental.CustomerId);
            if (result.Success)
                return RedirectToAction(nameof(Index));

            ModelState.AddModelError(string.Empty, result.Error!);
        }

        await PopulateListsAsync(rental.MovieId, rental.CustomerId);
        return View(rental);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Return(int id)
    {
        var result = await _rentalService.ReturnAsync(id);
        if (!result.Success)
            TempData["Error"] = result.Error;

        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateListsAsync(int? movieId = null, int? customerId = null)
    {
        var movies = await _catalog.Movies.AsNoTracking()
                                   .Where(m => m.IsAvailable)
                                   .OrderBy(m => m.Name).ToListAsync();
        var customers = await _rental.Customers.AsNoTracking()
                                     .OrderBy(c => c.Name).ToListAsync();

        ViewBag.MovieId = new SelectList(movies, nameof(Movie.Id), nameof(Movie.Name), movieId);
        ViewBag.CustomerId = new SelectList(customers, nameof(Customer.Id), nameof(Customer.Name), customerId);
    }
}
