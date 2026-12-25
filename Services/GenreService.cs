using AspCoreFirstApp.Models;
using AspCoreFirstApp.Repositories;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Services;

public class GenreService : IGenreService
{
    private readonly IGenericRepository<Genre> _genres;
    private readonly IMovieRepository _movies;
    private readonly IUnitOfWork _unitOfWork;

    public GenreService(IGenericRepository<Genre> genres, IMovieRepository movies, IUnitOfWork unitOfWork)
    {
        _genres = genres;
        _movies = movies;
        _unitOfWork = unitOfWork;
    }

    public Task<List<Genre>> GetAllAsync() => _genres.Query().OrderBy(g => g.Name).ToListAsync();

    public Task<bool> ExistsAsync(Guid id) => _genres.Query().AnyAsync(g => g.Id == id);

    public async Task CreateAsync(Genre genre)
    {
        await _genres.AddAsync(genre);
        await _unitOfWork.SaveCatalogAsync();
    }

    public Task<Genre?> GetByIdAsync(Guid id) => _genres.GetByIdAsync(id);

    public async Task<bool> UpdateAsync(Guid id, string name)
    {
        var genre = await _genres.GetByIdAsync(id);
        if (genre == null) return false;

        genre.Name = name;
        await _unitOfWork.SaveCatalogAsync();
        return true;
    }

    // 8. Vrai seulement si aucun film n'a ce genre.
    // Équivalent avec All : _movies.Query().AllAsync(m => m.GenreId != genreId)
    public async Task<bool> CanDeleteGenreAsync(Guid genreId) =>
        !await _movies.Query().AnyAsync(m => m.GenreId == genreId);

    public async Task<OperationResult> DeleteAsync(Guid id)
    {
        var genre = await _genres.GetByIdAsync(id);
        if (genre == null)
            return OperationResult.Fail("Genre introuvable.");

        if (!await CanDeleteGenreAsync(id))
            return OperationResult.Fail($"Le genre « {genre.Name} » contient des films : il ne peut pas être supprimé.");

        _genres.Remove(genre);
        await _unitOfWork.SaveCatalogAsync();
        return OperationResult.Ok();
    }
}
