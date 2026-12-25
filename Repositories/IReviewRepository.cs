using AspCoreFirstApp.Models;

namespace AspCoreFirstApp.Repositories;

// N'hérite pas de IGenericRepository<T> : MongoDB n'a ni DbContext, ni DbSet,
// ni suivi des modifications, donc ni Update(entity) ni SaveChanges().
public interface IReviewRepository
{
    Task<List<Review>> GetByMovieAsync(int movieId);
    Task AddAsync(Review review);
    Task<(double? Average, int Count)> GetAverageRatingAsync(int movieId);
}
