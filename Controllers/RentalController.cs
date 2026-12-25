using AspCoreFirstApp.Models;
using AspCoreFirstApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AspCoreFirstApp.Controllers;

public class RentalController : Controller
{
    private readonly IRentalService _rentals;
    private readonly IMovieService _movies;
    private readonly ICustomerService _customers;

    public RentalController(IRentalService rentals, IMovieService movies, ICustomerService customers)
    {
        _rentals = rentals;
        _movies = movies;
        _customers = customers;
    }

    public async Task<IActionResult> Index() => View(await _rentals.GetAllAsync());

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
