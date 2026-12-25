using AspCoreFirstApp.Models;
using AspCoreFirstApp.Services;
using AspCoreFirstApp.ViewModel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AspCoreFirstApp.Controllers;

public class MovieController : Controller
{
    private readonly IMovieService _movies;
    private readonly IGenreService _genres;
    private readonly IRentalService _rentals;
    private readonly ICustomerService _customers;
    private readonly IReviewService _reviews;

    public MovieController(IMovieService movies, IGenreService genres, IRentalService rentals,
                           ICustomerService customers, IReviewService reviews)
    {
        _movies = movies;
        _genres = genres;
        _rentals = rentals;
        _customers = customers;
        _reviews = reviews;
    }

    // GET /Movie?sortOrder=name_desc&page=2&pageSize=5
    public async Task<IActionResult> Index(string? sortOrder, int page = 1, int pageSize = 5)
    {
        pageSize = Math.Clamp(pageSize, 1, 50);

        ViewData["CurrentSort"] = sortOrder;
        ViewData["NameSortParm"] = string.IsNullOrEmpty(sortOrder) ? "name_desc" : "";
        ViewData["GenreSortParm"] = sortOrder == "genre" ? "genre_desc" : "genre";
        ViewData["IdSortParm"] = sortOrder == "id" ? "id_desc" : "id";

        return View(await _movies.GetPageAsync(sortOrder, page, pageSize));
    }

    // ------------------------------------------------------------------ Details
    public async Task<IActionResult> Details(int id)
    {
        var movie = await _movies.GetWithGenreAsync(id);
        if (movie == null)
            return NotFound();

        var reviews = await _reviews.GetForMovieAsync(id);

        var vm = new MovieDetailsViewModel
        {
            Movie = movie,
            Renters = await _rentals.GetRentersAsync(id),
            Reviews = reviews.Reviews,
            AverageRating = reviews.Average,
            ReviewCount = reviews.Count,
            ReviewsAvailable = reviews.IsAvailable
        };

        if (movie.IsAvailable)
        {
            vm.CustomerOptions = (await _customers.GetAllAsync())
                .Select(c => new SelectListItem { Text = c.Name, Value = c.Id.ToString() })
                .ToList();
        }

        return View(vm);
    }

    // ------------------------------------------------------------------ Rent
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rent(int id, int customerId)
    {
        ShowResult(await _rentals.RentAsync(id, customerId), "Film loué avec succès.");
        return RedirectToAction(nameof(Details), new { id });
    }

    // ------------------------------------------------------------------ Avis
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(int movieId, string? author, int rating, string? comment,
                                               string? tags, string? language, bool spoiler = false)
    {
        var result = await _reviews.AddAsync(movieId, author, rating, comment, tags, language, spoiler);
        ShowResult(result, "Merci pour votre avis !");
        return RedirectToAction(nameof(Details), new { id = movieId });
    }

    // ------------------------------------------------------------------ Create
    public async Task<IActionResult> Create()
    {
        await PopulateGenresAsync();
        return View(new Movie());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)
    {
        await ValidateGenreAsync(movie.GenreId);

        if (!ModelState.IsValid)
        {
            await PopulateGenresAsync(movie.GenreId);
            return View(movie);
        }

        await _movies.CreateAsync(movie);
        return RedirectToAction(nameof(Index));
    }

    // ------------------------------------------------------------------ Edit
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var movie = await _movies.GetWithGenreAsync(id.Value);
        if (movie == null) return NotFound();

        await PopulateGenresAsync(movie.GenreId);
        return View(movie);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,GenreId")] Movie input)
    {
        if (id != input.Id) return NotFound();

        await ValidateGenreAsync(input.GenreId);
        if (!ModelState.IsValid)
        {
            await PopulateGenresAsync(input.GenreId);
            return View(input);
        }

        if (!await _movies.UpdateAsync(id, input.Name, input.GenreId))
            return NotFound();

        return RedirectToAction(nameof(Index));
    }

    // ------------------------------------------------------------------ Delete
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var movie = await _movies.GetWithGenreAsync(id.Value);
        if (movie == null) return NotFound();

        return View(movie);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _movies.DeleteAsync(id);
        if (result.Success)
            return RedirectToAction(nameof(Index));

        TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Details), new { id });
    }

    // ------------------------------------------------------------------ Client
    public async Task<IActionResult> CustomerDetails(int id)
    {
        var customer = await _customers.GetWithMembershipAsync(id);
        if (customer == null)
            return NotFound();

        return View(customer);
    }

    // ------------------------------------------------------------------ Helpers
    private void ShowResult(OperationResult result, string successMessage)
    {
        if (result.Success)
            TempData["Success"] = successMessage;
        else
            TempData["Error"] = result.Error;
    }

    private async Task ValidateGenreAsync(Guid genreId)
    {
        if (genreId == Guid.Empty || !await _genres.ExistsAsync(genreId))
            ModelState.AddModelError(nameof(Movie.GenreId), "Veuillez choisir un genre valide.");
    }

    private async Task PopulateGenresAsync(object? selectedGenre = null)
    {
        ViewBag.GenreId = new SelectList(await _genres.GetAllAsync(),
            nameof(Genre.Id), nameof(Genre.Name), selectedGenre);
    }
}
