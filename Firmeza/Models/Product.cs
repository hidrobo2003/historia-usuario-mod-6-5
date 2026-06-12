using System.ComponentModel.DataAnnotations;

namespace Firmeza.Models;

public class Product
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

    [Range(typeof(decimal), "0", "999999999999.99")]
    public decimal UnitPrice { get; set; }

    [Range(typeof(decimal), "0", "999999999999.99")]
    public decimal Stock { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<SaleItem> SaleItems { get; set; } = new List<SaleItem>();
}
