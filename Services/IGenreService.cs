using AspCoreFirstApp.Models;

namespace AspCoreFirstApp.Services;

public interface IGenreService
{
    Task<List<Genre>> GetAllAsync();
    Task<bool> ExistsAsync(Guid id);
    Task CreateAsync(Genre genre);
    Task<bool> CanDeleteGenreAsync(Guid genreId);          // 8
    Task<OperationResult> DeleteAsync(Guid id);
}
