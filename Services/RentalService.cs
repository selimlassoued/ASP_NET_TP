using AspCoreFirstApp.Data;
using AspCoreFirstApp.Models;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Services;

public record RentalResult(bool Success, string? Error = null)
{
    public static RentalResult Ok() => new(true);
    public static RentalResult Fail(string error) => new(false, error);
}


public class RentalService
{
    private readonly ApplicationDbContext _catalog;
    private readonly RentalDbContext _rental;
    private readonly ILogger<RentalService> _logger;

    public RentalService(ApplicationDbContext catalog, RentalDbContext rental, ILogger<RentalService> logger)
    {
        _catalog = catalog;
        _rental = rental;
        _logger = logger;
    }

    public async Task<RentalResult> RentAsync(int movieId, int customerId)
    {
        if (!await _rental.Customers.AnyAsync(c => c.Id == customerId))
            return RentalResult.Fail("Client introuvable.");

        var movie = await _catalog.Movies.FindAsync(movieId);
        if (movie == null)
            return RentalResult.Fail("Film introuvable.");
        if (!movie.IsAvailable)
            return RentalResult.Fail("Ce film est déjà loué.");


        movie.IsAvailable = false;
        try
        {
            await _catalog.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return RentalResult.Fail("Ce film vient d'être loué par quelqu'un d'autre.");
        }

        try
        {
            _rental.Rentals.Add(new Rental
            {
                MovieId = movieId,
                CustomerId = customerId,
                RentedAt = DateTime.UtcNow
            });
            await _rental.SaveChangesAsync();
        }
        catch (Exception ex)
        {

            _logger.LogError(ex, "Échec de l'enregistrement de la location, compensation.");
            movie.IsAvailable = true;
            await _catalog.SaveChangesAsync();
            return RentalResult.Fail("La location n'a pas pu être enregistrée. Le film reste disponible.");
        }

        return RentalResult.Ok();
    }

    public async Task<RentalResult> ReturnAsync(int rentalId)
    {
        var rental = await _rental.Rentals.FindAsync(rentalId);
        if (rental == null)
            return RentalResult.Fail("Location introuvable.");

        _rental.Rentals.Remove(rental);
        await _rental.SaveChangesAsync();

        try
        {
            var movie = await _catalog.Movies.FindAsync(rental.MovieId);
            if (movie != null)
            {
                movie.IsAvailable = true;
                await _catalog.SaveChangesAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Échec de la remise en disponibilité, compensation.");
            _rental.Rentals.Add(new Rental
            {
                MovieId = rental.MovieId,
                CustomerId = rental.CustomerId,
                RentedAt = rental.RentedAt
            });
            await _rental.SaveChangesAsync();
            return RentalResult.Fail("Le retour n'a pas pu être enregistré.");
        }

        return RentalResult.Ok();
    }
}
