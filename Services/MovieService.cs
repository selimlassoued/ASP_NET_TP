using AspCoreFirstApp.Models;
using AspCoreFirstApp.Repositories;
using AspCoreFirstApp.ViewModel;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Services;

public class MovieService : IMovieService
{
    private readonly IMovieRepository _movies;
    private readonly IGenericRepository<Genre> _genres;
    private readonly IGenericRepository<Rental> _rentals;
    private readonly IUnitOfWork _unitOfWork;

    public MovieService(IMovieRepository movies, IGenericRepository<Genre> genres,
                        IGenericRepository<Rental> rentals, IUnitOfWork unitOfWork)
    {
        _movies = movies;
        _genres = genres;
        _rentals = rentals;
        _unitOfWork = unitOfWork;
    }

    // ---------------------------------------------------------------- Catalogue
    public Task<PaginatedList<Movie>> GetPageAsync(string? sortOrder, int page, int pageSize)
    {
        IQueryable<Movie> movies = _movies.Query().Include(m => m.Genre);

        movies = sortOrder switch
        {
            "name_desc"  => movies.OrderByDescending(m => m.Name),
            "genre"      => movies.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Name),
            "genre_desc" => movies.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Name),
            "id"         => movies.OrderBy(m => m.Id),
            "id_desc"    => movies.OrderByDescending(m => m.Id),
            _            => movies.OrderBy(m => m.Name),
        };

        return PaginatedList<Movie>.CreateAsync(movies, page, pageSize);
    }

    public Task<Movie?> GetWithGenreAsync(int id) =>
        _movies.Query().Include(m => m.Genre).FirstOrDefaultAsync(m => m.Id == id);

    public async Task<List<Movie>> GetAvailableAsync() =>
        (await _movies.GetAvailableAsync()).OrderBy(m => m.Name).ToList();

    public async Task CreateAsync(Movie movie)
    {
        movie.IsAvailable = true;       // imposé par le serveur, jamais lu depuis le formulaire
        await _movies.AddAsync(movie);
        await _unitOfWork.SaveCatalogAsync();
    }

    public async Task<bool> UpdateAsync(int id, string name, Guid genreId)
    {
        var movie = await _movies.GetByIdAsync(id);
        if (movie == null) return false;

        // Entité suivie : EF détecte les changements, Update() est inutile ici.
        movie.Name = name;
        movie.GenreId = genreId;
        await _unitOfWork.SaveCatalogAsync();
        return true;
    }

    public async Task<OperationResult> DeleteAsync(int id)
    {
        // Rental.MovieId est une référence logique : la base ne peut pas bloquer la suppression.
        if (await _rentals.Query().AnyAsync(r => r.MovieId == id && r.ReturnedAt == null))
            return OperationResult.Fail("Ce film est en cours de location : il ne peut pas être supprimé.");

        var movie = await _movies.GetByIdAsync(id);
        if (movie != null)
        {
            _movies.Remove(movie);
            await _unitOfWork.SaveCatalogAsync();
        }
        return OperationResult.Ok();
    }

    // ---------------------------------------------------------------- LINQ
    // 1. Films d'un genre choisi par l'utilisateur
    public Task<List<Movie>> GetByGenreNameAsync(string genreName) =>
        _movies.Query()
               .Include(m => m.Genre)
               .Where(m => m.Genre!.Name == genreName)
               .OrderBy(m => m.Name)
               .ToListAsync();

    // 2. Tri par nom, puis par genre
    public Task<List<Movie>> GetAllOrderedAsync() =>
        _movies.Query()
               .Include(m => m.Genre)
               .OrderBy(m => m.Name)
               .ThenBy(m => m.Genre!.Name)
               .ToListAsync();

    // 3. Films par GenreId
    public Task<List<Movie>> GetByGenreIdAsync(Guid genreId) => _movies.GetByGenreAsync(genreId);

    // 4. Films disponibles d'un genre, avec tri et pagination
    public Task<PaginatedList<Movie>> GetAvailableByGenreAsync(Guid genreId, string? sort, int page, int pageSize) =>
        PaginatedList<Movie>.CreateAsync(AvailableByGenreQuery(genreId, sort), page, pageSize);

    private IQueryable<Movie> AvailableByGenreQuery(Guid genreId, string? sort)
    {
        var query = _movies.Query()
                           .Include(m => m.Genre)
                           .Where(m => m.IsAvailable && m.GenreId == genreId);

        // Id en second critère : l'ordre reste stable d'une page à l'autre.
        return sort == "name_desc"
            ? query.OrderByDescending(m => m.Name).ThenBy(m => m.Id)
            : query.OrderBy(m => m.Name).ThenBy(m => m.Id);
    }

    public async Task<SqlComparisonVm> CompareSqlAsync(Guid genreId, string? sort, int page, int pageSize)
    {
        var skip = (Math.Max(1, page) - 1) * pageSize;

        // Bonne version : tout est traduit en SQL, exécuté au ToListAsync final.
        var deferred = AvailableByGenreQuery(genreId, sort).Skip(skip).Take(pageSize);
        var deferredRows = await deferred.ToListAsync();

        // Mauvaise version, volontaire : ToListAsync trop tôt. Toute la table est chargée,
        // puis Where / OrderBy / Skip / Take s'exécutent en mémoire, dans l'application.
        var source = _movies.Query().Include(m => m.Genre);
        var allMovies = await source.ToListAsync();
        _ = allMovies.Where(m => m.IsAvailable && m.GenreId == genreId)
                     .OrderBy(m => m.Name)
                     .Skip(skip)
                     .Take(pageSize)
                     .ToList();

        return new SqlComparisonVm
        {
            DeferredSql = deferred.ToQueryString(),
            DeferredRowsRead = deferredRows.Count,
            EarlySql = source.ToQueryString(),
            EarlyRowsRead = allMovies.Count
        };
    }

    // 5. Projection : seules les colonnes utiles sont lues
    public Task<List<MovieListItemVm>> GetMovieListAsync() =>
        _movies.Query()
               .OrderBy(m => m.Name)
               .Select(m => new MovieListItemVm
               {
                   Name = m.Name,
                   GenreName = m.Genre!.Name,
                   IsAvailable = m.IsAvailable
               })
               .ToListAsync();

    // 6. Nombre de films par genre, genres vides compris
    public async Task<List<GenreCountVm>> GetMovieCountByGenreAsync()
    {
        // GroupBy sur les films : un genre sans film n'a aucun groupe, donc n'apparaît pas ici.
        var counts = await _movies.Query()
            .GroupBy(m => m.GenreId)
            .Select(g => new { GenreId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.GenreId, x => x.Count);

        // On repart donc de tous les genres, avec 0 pour les absents.
        var genres = await _genres.GetAllAsync();
        return genres
            .Select(g => new GenreCountVm { GenreName = g.Name, MovieCount = counts.GetValueOrDefault(g.Id) })
            .OrderByDescending(x => x.MovieCount)
            .ThenBy(x => x.GenreName)
            .ToList();
    }

    // 7. Filtres optionnels : chaque Where n'est ajouté que si le critère est renseigné
    public Task<List<Movie>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable)
    {
        IQueryable<Movie> query = _movies.Query().Include(m => m.Genre);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var lowered = keyword.Trim().ToLower();
            query = query.Where(m => m.Name.ToLower().Contains(lowered));
        }

        if (genreId.HasValue)
            query = query.Where(m => m.GenreId == genreId.Value);

        if (onlyAvailable)
            query = query.Where(m => m.IsAvailable);

        return query.OrderBy(m => m.Name).ToListAsync();
    }
}
