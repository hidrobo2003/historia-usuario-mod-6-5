using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Firmeza.Models;

public class SaleItem
{
    public int Id { get; set; }

    public int SaleId { get; set; }

    [ForeignKey(nameof(SaleId))]
    public Sale Sale { get; set; } = null!;

    public int ProductId { get; set; }

    [ForeignKey(nameof(ProductId))]
    public Product Product { get; set; } = null!;

    [Range(typeof(decimal), "0.01", "999999999999.99")]
    public decimal Quantity { get; set; }

    [Range(typeof(decimal), "0", "999999999999.99")]
    public decimal UnitPrice { get; set; }

    [Range(typeof(decimal), "0", "999999999999.99")]
    public decimal Discount { get; set; }

    [Range(typeof(decimal), "0", "999999999999.99")]
    public decimal LineTotal { get; set; }
}
