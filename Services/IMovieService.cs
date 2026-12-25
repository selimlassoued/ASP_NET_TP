using AspCoreFirstApp.Models;
using AspCoreFirstApp.ViewModel;

namespace AspCoreFirstApp.Services;

public interface IMovieService
{
    // Catalogue
    Task<PaginatedList<Movie>> GetPageAsync(string? sortOrder, int page, int pageSize);
    Task<Movie?> GetWithGenreAsync(int id);
    Task<List<Movie>> GetAvailableAsync();
    Task CreateAsync(Movie movie);
    Task<bool> UpdateAsync(int id, string name, Guid genreId);
    Task<OperationResult> DeleteAsync(int id);

    // Requêtes LINQ du TP4
    Task<List<Movie>> GetByGenreNameAsync(string genreName);                          // 1
    Task<List<Movie>> GetAllOrderedAsync();                                           // 2
    Task<List<Movie>> GetByGenreIdAsync(Guid genreId);                                // 3
    Task<PaginatedList<Movie>> GetAvailableByGenreAsync(Guid genreId, string? sort, int page, int pageSize); // 4
    Task<SqlComparisonVm> CompareSqlAsync(Guid genreId, string? sort, int page, int pageSize);
    Task<List<MovieListItemVm>> GetMovieListAsync();                                  // 5
    Task<List<GenreCountVm>> GetMovieCountByGenreAsync();                             // 6
    Task<List<Movie>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable); // 7
}
