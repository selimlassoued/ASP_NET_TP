namespace AspCoreFirstApp.Models;

public class Rental
{
    public int Id { get; set; }

    public int MovieId { get; set; }

    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }

    public DateTime RentedAt { get; set; }

    // Null tant que le film n'est pas rendu.
    public DateTime? ReturnedAt { get; set; }
}
