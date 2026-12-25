using AspCoreFirstApp.Models;
using AspCoreFirstApp.Services;
using AspCoreFirstApp.ViewModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AspCoreFirstApp.Controllers;

// Page de démonstration : le résultat de chaque requête LINQ du TP4.
[Authorize(Roles = AppRoles.Admin)]
public class LinqController : Controller
{
    private const int PageSize = 2;

    private readonly IMovieService _movies;
    private readonly IGenreService _genres;
    private readonly IRentalService _rentals;
    private readonly ICustomerService _customers;

    public LinqController(IMovieService movies, IGenreService genres,
                          IRentalService rentals, ICustomerService customers)
    {
        _movies = movies;
        _genres = genres;
        _rentals = rentals;
        _customers = customers;
    }

    public async Task<IActionResult> Index(Guid? genreId, string? keyword, bool onlyAvailable = false,
                                           int? customerId = null, string? sort = null, int page = 1)
    {
        var genres = await _genres.GetAllAsync();
        var customers = await _customers.GetAllAsync();
        var genre = genres.FirstOrDefault(g => g.Id == genreId) ?? genres.FirstOrDefault() ?? new Genre();
        var customer = customers.FirstOrDefault(c => c.Id == customerId) ?? customers.FirstOrDefault() ?? new Customer();

        var availablePage = await _movies.GetAvailableByGenreAsync(genre.Id, sort, page, PageSize);

        return View(new LinqDemoViewModel
        {
            GenreId = genre.Id,
            GenreName = genre.Name,
            Keyword = keyword,
            OnlyAvailable = onlyAvailable,
            CustomerId = customer.Id,
            Sort = sort,
            Genres = new SelectList(genres, nameof(Genre.Id), nameof(Genre.Name), genre.Id),
            Customers = new SelectList(customers, nameof(Customer.Id), nameof(Customer.Name), customer.Id),

            ByGenreName = await _movies.GetByGenreNameAsync(genre.Name),
            Ordered = await _movies.GetAllOrderedAsync(),
            ByGenreId = await _movies.GetByGenreIdAsync(genre.Id),
            AvailablePage = availablePage,
            Sql = await _movies.CompareSqlAsync(genre.Id, sort, availablePage.PageIndex, PageSize),
            MovieList = await _movies.GetMovieListAsync(),
            CountByGenre = await _movies.GetMovieCountByGenreAsync(),
            // Sans genre choisi dans le formulaire, la recherche porte sur tout le catalogue.
            SearchResults = await _movies.SearchAsync(keyword, genreId, onlyAvailable),
            CanDeleteGenre = await _genres.CanDeleteGenreAsync(genre.Id),
            LastRentals = await _rentals.GetLastRentalsAsync(customer.Id, 3),
            MostRented = await _rentals.GetMostRentedMoviesAsync(5),
            NeverRented = await _rentals.GetNeverRentedMoviesAsync(),
            AverageRentals = await _rentals.GetAverageRentalsPerCustomerAsync(),
            History = await _rentals.GetRentalHistoryAsync(customer.Id)
        });
    }
}
