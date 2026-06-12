using System.ComponentModel.DataAnnotations;

namespace Firmeza.Api.Contracts.Products;

public class ProductUpdateDto
{
    [Required]
    [StringLength(80)]
    public string Sku { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [Range(0d, 999999999999.99d)]
    public decimal UnitPrice { get; set; }

    [Range(0d, 999999999999.99d)]
    public decimal Stock { get; set; }

    public bool IsActive { get; set; } = true;
}
