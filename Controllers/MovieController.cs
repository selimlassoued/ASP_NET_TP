using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using AspCoreFirstApp.Data;
using AspCoreFirstApp.Models;
using AspCoreFirstApp.Services;
using AspCoreFirstApp.ViewModel;

namespace AspCoreFirstApp.Controllers;

public class MovieController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly RentalDbContext _rentalDb;
    private readonly ReviewService _reviews;
    private readonly RentalService _rentalService;
    private readonly ILogger<MovieController> _logger;

    public MovieController(ApplicationDbContext db, RentalDbContext rentalDb, ReviewService reviews,
                           RentalService rentalService, ILogger<MovieController> logger)
    {
        _db = db;
        _rentalDb = rentalDb;
        _reviews = reviews;
        _rentalService = rentalService;
        _logger = logger;
    }

    // GET /Movie?sortOrder=name_desc&page=2&pageSize=5
    public async Task<IActionResult> Index(string? sortOrder, int page = 1, int pageSize = 5)
    {
        pageSize = Math.Clamp(pageSize, 1, 50);

        ViewData["CurrentSort"] = sortOrder;
        ViewData["NameSortParm"] = string.IsNullOrEmpty(sortOrder) ? "name_desc" : "";
        ViewData["GenreSortParm"] = sortOrder == "genre" ? "genre_desc" : "genre";
        ViewData["IdSortParm"] = sortOrder == "id" ? "id_desc" : "id";

        // Include : on affiche le NOM du genre, pas son Guid.
        IQueryable<Movie> movies = _db.Movies.AsNoTracking().Include(m => m.Genre);

        movies = sortOrder switch
        {
            "name_desc"  => movies.OrderByDescending(m => m.Name),
            "genre"      => movies.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Name),
            "genre_desc" => movies.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Name),
            "id"         => movies.OrderBy(m => m.Id),
            "id_desc"    => movies.OrderByDescending(m => m.Id),
            _            => movies.OrderBy(m => m.Name),
        };

        return View(await PaginatedList<Movie>.CreateAsync(movies, page, pageSize));
    }

    // ------------------------------------------------------------------ Details
    // Film (SQL Server) + locataires (SQL Server, autre base) + avis et moyenne (MongoDB).
    public async Task<IActionResult> Details(int id)
    {
        var movie = await _db.Movies.AsNoTracking()
                                    .Include(m => m.Genre)
                                    .FirstOrDefaultAsync(m => m.Id == id);
        if (movie == null)
            return NotFound();

        var vm = new MovieDetailsViewModel { Movie = movie };

        vm.Renters = await _rentalDb.Rentals.AsNoTracking()
                                    .Where(r => r.MovieId == id)
                                    .Select(r => r.Customer!)
                                    .Distinct()
                                    .ToListAsync();

        if (movie.IsAvailable)
        {
            vm.CustomerOptions = await _rentalDb.Customers.AsNoTracking()
                .OrderBy(c => c.Name)
                .Select(c => new SelectListItem { Text = c.Name, Value = c.Id.ToString() })
                .ToListAsync();
        }

        try
        {
            vm.Reviews = await _reviews.GetByMovieAsync(id);
            (vm.AverageRating, vm.ReviewCount) = await _reviews.GetAverageRatingAsync(id);
        }
        catch (Exception ex) when (ex is MongoDB.Driver.MongoException or TimeoutException)
        {
            _logger.LogWarning(ex, "MongoDB indisponible");
            vm.ReviewsAvailable = false;
        }

        return View(vm);
    }

    // ------------------------------------------------------------------ Rent
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rent(int id, int customerId)
    {
        var result = await _rentalService.RentAsync(id, customerId);

        if (result.Success)
            TempData["Success"] = "Film loué avec succès.";
        else
            TempData["Error"] = result.Error;

        return RedirectToAction(nameof(Details), new { id });
    }

    // ------------------------------------------------------------------ Avis
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(int movieId, string? author, int rating, string? comment,
                                               string? tags, string? language, bool spoiler = false)
    {
        if (!await _db.Movies.AnyAsync(m => m.Id == movieId))
            return NotFound();

        if (rating < 1 || rating > 5)
        {
            TempData["Error"] = "La note doit être comprise entre 1 et 5.";
            return RedirectToAction(nameof(Details), new { id = movieId });
        }

        // Seuls les champs renseignés sont écrits : chaque document peut avoir
        // une structure différente.
        var review = new Review
        {
            MovieId = movieId,
            Author = string.IsNullOrWhiteSpace(author) ? "Anonyme" : author.Trim(),
            Rating = rating,
            Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim(),
            Tags = string.IsNullOrWhiteSpace(tags)
                ? null
                : tags.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList(),
            Language = string.IsNullOrWhiteSpace(language) ? null : language,
            Spoiler = spoiler ? true : null
        };

        try
        {
            await _reviews.AddAsync(review);
            TempData["Success"] = "Merci pour votre avis !";
        }
        catch (Exception ex) when (ex is MongoDB.Driver.MongoException or TimeoutException)
        {
            _logger.LogWarning(ex, "MongoDB indisponible");
            TempData["Error"] = "Impossible d'enregistrer l'avis : MongoDB n'est pas joignable.";
        }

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

        movie.IsAvailable = true;       // imposé par le serveur, jamais lu depuis le formulaire
        _db.Movies.Add(movie);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    // ------------------------------------------------------------------ Edit
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var movie = await _db.Movies.FindAsync(id);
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


        var movie = await _db.Movies.FindAsync(id);
        if (movie == null) return NotFound();

        movie.Name = input.Name;
        movie.GenreId = input.GenreId;
        await _db.SaveChangesAsync();  
        return RedirectToAction(nameof(Index));
    }

    
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var movie = await _db.Movies.AsNoTracking()
                                    .Include(m => m.Genre)
                                    .FirstOrDefaultAsync(m => m.Id == id);
        if (movie == null) return NotFound();

        return View(movie);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        if (await _rentalDb.Rentals.AnyAsync(r => r.MovieId == id))
        {
            TempData["Error"] = "Ce film est en cours de location : il ne peut pas être supprimé.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var movie = await _db.Movies.FindAsync(id);
        if (movie != null)
        {
            _db.Movies.Remove(movie);
            await _db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    // ------------------------------------------------------------------ Client
    public async Task<IActionResult> CustomerDetails(int id)
    {
        var customer = await _rentalDb.Customers.AsNoTracking()
                                      .Include(c => c.MembershipType)
                                      .FirstOrDefaultAsync(c => c.Id == id);
        if (customer == null)
            return NotFound();

        return View(customer);
    }

    // ------------------------------------------------------------------ Helpers
    private async Task ValidateGenreAsync(Guid genreId)
    {
        if (genreId == Guid.Empty || !await _db.Genres.AnyAsync(g => g.Id == genreId))
            ModelState.AddModelError(nameof(Movie.GenreId), "Veuillez choisir un genre valide.");
    }

    private async Task PopulateGenresAsync(object? selectedGenre = null)
    {
        var genres = await _db.Genres.AsNoTracking().OrderBy(g => g.Name).ToListAsync();
        ViewBag.GenreId = new SelectList(genres, nameof(Genre.Id), nameof(Genre.Name), selectedGenre);
    }
}
