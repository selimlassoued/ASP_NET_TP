namespace AspCoreFirstApp.ViewModel;

// Ligne de la liste des locations.
public class RentalListItemVm
{
    public int Id { get; set; }
    public string MovieTitle { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public DateTime RentedAt { get; set; }
    public DateTime? ReturnedAt { get; set; }
}

// Historique d'un client.
public class RentalHistoryVm
{
    public int RentalId { get; set; }
    public string MovieTitle { get; set; } = "";
    public DateTime RentedAt { get; set; }
    public DateTime? ReturnedAt { get; set; }
}

public class MostRentedMovieVm
{
    public string MovieTitle { get; set; } = "";
    public int RentalCount { get; set; }
}
