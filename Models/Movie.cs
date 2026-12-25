using System.ComponentModel.DataAnnotations;

namespace AspCoreFirstApp.Models;

public class Movie
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom du film est obligatoire.")]
    [StringLength(100, MinimumLength = 2,
        ErrorMessage = "Le nom du film doit contenir entre 2 et 100 caractères.")]
    [Display(Name = "Nom")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Genre")]
    public Guid GenreId { get; set; }
    public Genre? Genre { get; set; }


    // Vérifié dans le WHERE de chaque UPDATE : empêche de louer deux fois le même film.
    [ConcurrencyCheck]
    [Display(Name = "Disponible")]
    public bool IsAvailable { get; set; } = true;
}
