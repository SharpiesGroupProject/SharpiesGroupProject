using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MealCraft.Models;

[Table("RecipeIngredient")]
public class Ingredient
{
    public int Id { get; set; }
    public int RecipeId { get; set; }
    public int? ProductId { get; set; }

    [Required, StringLength(120)]
    public string Name { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.01", "100000")]
    public decimal Quantity { get; set; }

    [StringLength(50)]
    public string Unit { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }

    public Recipe Recipe { get; set; } = null!;
    public Product? Product { get; set; }
    public List<GroceryItemSource> GroceryItemSources { get; set; } = new();
}
