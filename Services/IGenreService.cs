using AspCoreFirstApp.Models;

namespace AspCoreFirstApp.Services;

public interface IGenreService
{
    Task<List<Genre>> GetAllAsync();
    Task<bool> ExistsAsync(Guid id);
    Task<Genre?> GetByIdAsync(Guid id);
    Task CreateAsync(Genre genre);
    Task<bool> UpdateAsync(Guid id, string name);
    Task<bool> CanDeleteGenreAsync(Guid genreId);          // 8
    Task<OperationResult> DeleteAsync(Guid id);
}
