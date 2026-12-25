using AspCoreFirstApp.Models;

namespace AspCoreFirstApp.Repositories;

public interface IMovieRepository : IGenericRepository<Movie>
{
    Task<List<Movie>> GetByGenreAsync(Guid genreId);
    Task<List<Movie>> GetAvailableAsync();
}
