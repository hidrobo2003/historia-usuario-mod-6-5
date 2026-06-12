using System.ComponentModel.DataAnnotations;

namespace Firmeza.Api.Contracts.Sales;

public class SaleCreateDto
{
    [Required]
    public int CustomerId { get; set; }

    [Required]
    [MinLength(1)]
    public List<SaleCreateItemDto> Items { get; set; } = [];
}
