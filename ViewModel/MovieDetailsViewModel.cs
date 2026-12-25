using AspCoreFirstApp.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AspCoreFirstApp.ViewModel;


public class MovieDetailsViewModel
{
    public Movie Movie { get; set; } = new();

    public List<Customer> Renters { get; set; } = new();

    public List<SelectListItem> CustomerOptions { get; set; } = new();

    public List<Review> Reviews { get; set; } = new();
    public double? AverageRating { get; set; }
    public int ReviewCount { get; set; }
    public bool ReviewsAvailable { get; set; } = true;
}
