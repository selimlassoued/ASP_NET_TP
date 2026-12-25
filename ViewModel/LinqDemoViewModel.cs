using AspCoreFirstApp.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AspCoreFirstApp.ViewModel;

// SQL des deux versions de la requête n°4, pour les comparer.
public class SqlComparisonVm
{
    public string DeferredSql { get; set; } = "";
    public int DeferredRowsRead { get; set; }
    public string EarlySql { get; set; } = "";
    public int EarlyRowsRead { get; set; }
}

public class LinqDemoViewModel
{
    // Critères choisis par l'utilisateur
    public Guid GenreId { get; set; }
    public string? Keyword { get; set; }
    public bool OnlyAvailable { get; set; }
    public int CustomerId { get; set; }
    public string? Sort { get; set; }
    public SelectList Genres { get; set; } = null!;
    public SelectList Customers { get; set; } = null!;
    public string GenreName { get; set; } = "";

    // Résultats
    public List<Movie> ByGenreName { get; set; } = new();                 // 1
    public List<Movie> Ordered { get; set; } = new();                     // 2
    public List<Movie> ByGenreId { get; set; } = new();                   // 3
    public PaginatedList<Movie> AvailablePage { get; set; } = null!;      // 4
    public SqlComparisonVm Sql { get; set; } = new();                     // 4
    public List<MovieListItemVm> MovieList { get; set; } = new();         // 5
    public List<GenreCountVm> CountByGenre { get; set; } = new();         // 6
    public List<Movie> SearchResults { get; set; } = new();               // 7
    public bool CanDeleteGenre { get; set; }                              // 8
    public List<RentalHistoryVm> LastRentals { get; set; } = new();       // 9
    public List<MostRentedMovieVm> MostRented { get; set; } = new();      // 10
    public List<Movie> NeverRented { get; set; } = new();                 // 11
    public double AverageRentals { get; set; }                            // 12
    public List<RentalHistoryVm> History { get; set; } = new();           // I.6
}
