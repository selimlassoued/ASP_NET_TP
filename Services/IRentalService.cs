using AspCoreFirstApp.Models;
using AspCoreFirstApp.ViewModel;

namespace AspCoreFirstApp.Services;

public interface IRentalService
{
    Task<OperationResult> RentAsync(int movieId, int customerId);
    Task<OperationResult> ReturnAsync(int rentalId);

    // Utilisateur connecté
    Task<OperationResult> RentForUserAsync(int movieId, string userId);
    Task<List<RentalHistoryVm>> GetMyRentalsAsync(string userId);
    Task<RentalListItemVm?> GetDetailsAsync(int rentalId, string userId, bool isAdmin);

    Task<List<RentalListItemVm>> GetAllAsync();
    Task<List<Customer>> GetRentersAsync(int movieId);

    Task<List<RentalHistoryVm>> GetRentalHistoryAsync(int customerId);        // I.6
    Task<List<RentalHistoryVm>> GetLastRentalsAsync(int customerId, int n);   // 9
    Task<List<MostRentedMovieVm>> GetMostRentedMoviesAsync(int top);          // 10
    Task<List<Movie>> GetNeverRentedMoviesAsync();                            // 11
    Task<double> GetAverageRentalsPerCustomerAsync();                         // 12
}
