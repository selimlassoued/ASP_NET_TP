using AspCoreFirstApp.Models;

namespace AspCoreFirstApp.Services;

// IsAvailable = false quand MongoDB n'est pas joignable.
public record MovieReviews(List<Review> Reviews, double? Average, int Count, bool IsAvailable);

public interface IReviewService
{
    Task<MovieReviews> GetForMovieAsync(int movieId);
    Task<OperationResult> AddAsync(int movieId, string? author, int rating, string? comment,
                                   string? tags, string? language, bool spoiler);
}
