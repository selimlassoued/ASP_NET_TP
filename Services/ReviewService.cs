using AspCoreFirstApp.Models;
using AspCoreFirstApp.Repositories;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;

namespace AspCoreFirstApp.Services;

public class ReviewService : IReviewService
{
    private readonly IReviewRepository _reviews;    // MongoDB
    private readonly IMovieRepository _movies;      // SQL Server
    private readonly ILogger<ReviewService> _logger;

    public ReviewService(IReviewRepository reviews, IMovieRepository movies, ILogger<ReviewService> logger)
    {
        _reviews = reviews;
        _movies = movies;
        _logger = logger;
    }

    public async Task<MovieReviews> GetForMovieAsync(int movieId)
    {
        try
        {
            var reviews = await _reviews.GetByMovieAsync(movieId);
            var (average, count) = await _reviews.GetAverageRatingAsync(movieId);
            return new MovieReviews(reviews, average, count, IsAvailable: true);
        }
        catch (Exception ex) when (ex is MongoException or TimeoutException)
        {
            _logger.LogWarning(ex, "MongoDB indisponible");
            return new MovieReviews(new List<Review>(), null, 0, IsAvailable: false);
        }
    }

    public async Task<OperationResult> AddAsync(int movieId, string? author, int rating, string? comment,
                                                string? tags, string? language, bool spoiler)
    {
        if (!await _movies.Query().AnyAsync(m => m.Id == movieId))
            return OperationResult.Fail("Film introuvable.");

        if (rating < 1 || rating > 5)
            return OperationResult.Fail("La note doit être comprise entre 1 et 5.");

        // Seuls les champs renseignés sont écrits dans le document.
        var review = new Review
        {
            MovieId = movieId,
            Author = string.IsNullOrWhiteSpace(author) ? "Anonyme" : author.Trim(),
            Rating = rating,
            Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim(),
            Tags = string.IsNullOrWhiteSpace(tags)
                ? null
                : tags.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList(),
            Language = string.IsNullOrWhiteSpace(language) ? null : language,
            Spoiler = spoiler ? true : null
        };

        try
        {
            await _reviews.AddAsync(review);
            return OperationResult.Ok();
        }
        catch (Exception ex) when (ex is MongoException or TimeoutException)
        {
            _logger.LogWarning(ex, "MongoDB indisponible");
            return OperationResult.Fail("Impossible d'enregistrer l'avis : MongoDB n'est pas joignable.");
        }
    }
}
