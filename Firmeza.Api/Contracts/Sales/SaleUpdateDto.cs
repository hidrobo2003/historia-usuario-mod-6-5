using System.ComponentModel.DataAnnotations;

namespace Firmeza.Api.Contracts.Sales;

public class SaleUpdateDto
{
    [Required]
    public int CustomerId { get; set; }

    [Required]
    [MinLength(1)]
    public List<SaleCreateItemDto> Items { get; set; } = [];

    [Required]
    public string Status { get; set; } = string.Empty;
}
