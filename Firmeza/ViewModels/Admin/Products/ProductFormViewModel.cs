using System.ComponentModel.DataAnnotations;

namespace Firmeza.ViewModels.Admin.Products;

public class ProductFormViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Required]
    [StringLength(80)]
    public string Sku { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal Stock { get; set; }

    public bool IsActive { get; set; } = true;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (UnitPrice < 0)
        {
            yield return new ValidationResult("El precio unitario no puede ser negativo.", [nameof(UnitPrice)]);
        }

        if (Stock < 0)
        {
            yield return new ValidationResult("El stock no puede ser negativo.", [nameof(Stock)]);
        }
    }
}
