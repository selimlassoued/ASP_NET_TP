using AspCoreFirstApp.Data;
using AspCoreFirstApp.Models;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace AspCoreFirstApp.Repositories;

public class ReviewRepository : IReviewRepository
{
    private readonly IMongoCollection<Review> _reviews;

    public ReviewRepository(IOptions<MongoDbSettings> options)
    {
        var settings = options.Value;
        var clientSettings = MongoClientSettings.FromConnectionString(settings.ConnectionString);

        clientSettings.ServerSelectionTimeout = TimeSpan.FromSeconds(3);
        var client = new MongoClient(clientSettings);
        var database = client.GetDatabase(settings.DatabaseName);

        _reviews = database.GetCollection<Review>("reviews");
    }

    public Task<List<Review>> GetByMovieAsync(int movieId) =>
        _reviews.Find(r => r.MovieId == movieId)
                .SortByDescending(r => r.CreatedAt)
                .ToListAsync();

    public Task AddAsync(Review review) => _reviews.InsertOneAsync(review);


    public async Task<(double? Average, int Count)> GetAverageRatingAsync(int movieId)
    {
        var result = await _reviews.Aggregate()
            .Match(r => r.MovieId == movieId)
            .Group(r => r.MovieId, g => new
            {
                Average = g.Average(r => r.Rating),
                Count = g.Count()
            })
            .FirstOrDefaultAsync();

        return result == null ? (null, 0) : (result.Average, result.Count);
    }
}
