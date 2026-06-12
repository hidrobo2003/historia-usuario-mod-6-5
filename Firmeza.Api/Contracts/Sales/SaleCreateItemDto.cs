using System.ComponentModel.DataAnnotations;

namespace Firmeza.Api.Contracts.Sales;

public class SaleCreateItemDto
{
    [Required]
    public int ProductId { get; set; }

    [Range(0.01d, 999999999999.99d)]
    public decimal Quantity { get; set; }

    [Range(0d, 999999999999.99d)]
    public decimal Discount { get; set; }
}
