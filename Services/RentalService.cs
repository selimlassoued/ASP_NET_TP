using AspCoreFirstApp.Models;
using AspCoreFirstApp.Repositories;
using AspCoreFirstApp.ViewModel;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Services;

public class RentalService : IRentalService
{
    private readonly IMovieRepository _movies;                  // base catalogue
    private readonly IGenericRepository<Rental> _rentals;       // base location
    private readonly IGenericRepository<Customer> _customers;   // base location
    private readonly ICustomerAccountService _accounts;         // lien compte / client
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<RentalService> _logger;

    public RentalService(IMovieRepository movies, IGenericRepository<Rental> rentals,
                         IGenericRepository<Customer> customers, ICustomerAccountService accounts,
                         IUnitOfWork unitOfWork, ILogger<RentalService> logger)
    {
        _movies = movies;
        _rentals = rentals;
        _customers = customers;
        _accounts = accounts;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    // ---------------------------------------------------------------- Louer / rendre
    public async Task<OperationResult> RentAsync(int movieId, int customerId)
    {
        if (!await _customers.Query().AnyAsync(c => c.Id == customerId))
            return OperationResult.Fail("Client introuvable.");

        var movie = await _movies.GetByIdAsync(movieId);
        if (movie == null)
            return OperationResult.Fail("Film introuvable.");
        if (!movie.IsAvailable)
            return OperationResult.Fail("Ce film est déjà loué.");

        movie.IsAvailable = false;
        try
        {
            await _unitOfWork.SaveCatalogAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return OperationResult.Fail("Ce film vient d'être loué par quelqu'un d'autre.");
        }

        try
        {
            await _rentals.AddAsync(new Rental
            {
                MovieId = movieId,
                CustomerId = customerId,
                RentedAt = DateTime.UtcNow
            });
            await _unitOfWork.SaveRentalAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Échec de l'enregistrement de la location, compensation.");
            movie.IsAvailable = true;
            await _unitOfWork.SaveCatalogAsync();
            return OperationResult.Fail("La location n'a pas pu être enregistrée. Le film reste disponible.");
        }

        return OperationResult.Ok();
    }

    // Le client est créé ici s'il n'a pas pu l'être à l'inscription.
    public async Task<OperationResult> RentForUserAsync(int movieId, string userId)
    {
        int customerId;
        try
        {
            customerId = await _accounts.EnsureCustomerAsync(userId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Client introuvable pour l'utilisateur connecté.");
            return OperationResult.Fail("Votre fiche client n'a pas pu être créée. Réessayez dans un instant.");
        }

        return await RentAsync(movieId, customerId);
    }

    public async Task<OperationResult> ReturnAsync(int rentalId)
    {
        var rental = await _rentals.GetByIdAsync(rentalId);
        if (rental == null)
            return OperationResult.Fail("Location introuvable.");
        if (rental.ReturnedAt != null)
            return OperationResult.Fail("Ce film a déjà été rendu.");

        rental.ReturnedAt = DateTime.UtcNow;        // la ligne est conservée pour l'historique
        await _unitOfWork.SaveRentalAsync();

        try
        {
            var movie = await _movies.GetByIdAsync(rental.MovieId);
            if (movie != null)
            {
                movie.IsAvailable = true;
                await _unitOfWork.SaveCatalogAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Échec de la remise en disponibilité, compensation.");
            rental.ReturnedAt = null;
            await _unitOfWork.SaveRentalAsync();
            return OperationResult.Fail("Le retour n'a pas pu être enregistré.");
        }

        return OperationResult.Ok();
    }

    // ---------------------------------------------------------------- Lecture
    public async Task<List<RentalListItemVm>> GetAllAsync()
    {
        var rentals = await _rentals.Query()
            .Include(r => r.Customer)
            .OrderByDescending(r => r.RentedAt)
            .ToListAsync();

        var titles = await GetTitlesAsync(rentals.Select(r => r.MovieId));

        return rentals.Select(r => ToListItem(r, titles)).ToList();
    }

    public async Task<List<RentalHistoryVm>> GetMyRentalsAsync(string userId)
    {
        var customerId = await _accounts.GetCustomerIdAsync(userId);
        return customerId == null ? new List<RentalHistoryVm>() : await GetRentalHistoryAsync(customerId.Value);
    }

    // Contrôle de propriété : un client ne voit que ses locations, un admin les voit toutes.
    // Null dans les deux cas « n'existe pas » et « pas à vous » : on ne révèle pas lequel.
    public async Task<RentalListItemVm?> GetDetailsAsync(int rentalId, string userId, bool isAdmin)
    {
        var rental = await _rentals.Query()
            .Include(r => r.Customer)
            .FirstOrDefaultAsync(r => r.Id == rentalId);
        if (rental == null)
            return null;

        if (!isAdmin && rental.CustomerId != await _accounts.GetCustomerIdAsync(userId))
            return null;

        return ToListItem(rental, await GetTitlesAsync(new[] { rental.MovieId }));
    }

    // Client qui a le film en ce moment
    public Task<List<Customer>> GetRentersAsync(int movieId) =>
        _rentals.Query()
                .Where(r => r.MovieId == movieId && r.ReturnedAt == null)
                .Select(r => r.Customer!)
                .Distinct()
                .ToListAsync();

    // I.6 Historique d'un client : le titre est dans l'autre base
    public async Task<List<RentalHistoryVm>> GetRentalHistoryAsync(int customerId)
    {
        var rentals = await _rentals.Query()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt)
            .ToListAsync();

        return await ToHistoryAsync(rentals);
    }

    // 9. Les n dernières locations d'un client
    public async Task<List<RentalHistoryVm>> GetLastRentalsAsync(int customerId, int n)
    {
        var rentals = await _rentals.Query()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt)
            .Take(n)
            .ToListAsync();

        return await ToHistoryAsync(rentals);
    }

    // 10. Films les plus loués
    public async Task<List<MostRentedMovieVm>> GetMostRentedMoviesAsync(int top)
    {
        var groups = await _rentals.Query()
            .GroupBy(r => r.MovieId)
            .Select(g => new { MovieId = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.MovieId)
            .Take(top)
            .ToListAsync();

        var titles = await GetTitlesAsync(groups.Select(g => g.MovieId));

        return groups.Select(g => new MostRentedMovieVm
        {
            MovieTitle = TitleOf(titles, g.MovieId),
            RentalCount = g.Count
        }).ToList();
    }

    // 11. Films jamais loués : les Id loués viennent d'une base, les films de l'autre
    public async Task<List<Movie>> GetNeverRentedMoviesAsync()
    {
        var rentedIds = await _rentals.Query().Select(r => r.MovieId).Distinct().ToListAsync();

        return await _movies.Query()
            .Include(m => m.Genre)
            .Where(m => !rentedIds.Contains(m.Id))
            .OrderBy(m => m.Name)
            .ToListAsync();
    }

    // 12. Moyenne par client, clients sans location compris
    public async Task<double> GetAverageRentalsPerCustomerAsync() =>
        await _customers.Query()
            .Select(c => (double?)c.Rentals.Count())
            .AverageAsync() ?? 0;       // null s'il n'y a aucun client

    // ---------------------------------------------------------------- Jointure en mémoire
    private async Task<List<RentalHistoryVm>> ToHistoryAsync(List<Rental> rentals)
    {
        var titles = await GetTitlesAsync(rentals.Select(r => r.MovieId));

        return rentals.Select(r => new RentalHistoryVm
        {
            RentalId = r.Id,
            MovieTitle = TitleOf(titles, r.MovieId),
            RentedAt = r.RentedAt,
            ReturnedAt = r.ReturnedAt
        }).ToList();
    }

    private static RentalListItemVm ToListItem(Rental r, Dictionary<int, string> titles) => new()
    {
        Id = r.Id,
        MovieTitle = TitleOf(titles, r.MovieId),
        CustomerName = r.Customer?.Name ?? "",
        RentedAt = r.RentedAt,
        ReturnedAt = r.ReturnedAt
    };

    // Une seule requête pour tous les titres (WHERE Id IN ...), jamais une par location (N+1).
    private Task<Dictionary<int, string>> GetTitlesAsync(IEnumerable<int> movieIds)
    {
        var ids = movieIds.Distinct().ToList();
        return _movies.Query()
                      .Where(m => ids.Contains(m.Id))
                      .Select(m => new { m.Id, m.Name })
                      .ToDictionaryAsync(m => m.Id, m => m.Name);
    }

    private static string TitleOf(Dictionary<int, string> titles, int movieId) =>
        titles.TryGetValue(movieId, out var title) ? title : $"(film #{movieId} introuvable)";
}
