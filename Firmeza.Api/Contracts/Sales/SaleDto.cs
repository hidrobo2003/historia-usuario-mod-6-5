namespace Firmeza.Api.Contracts.Sales;

public class SaleDto
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public DateTime SaleDateUtc { get; set; }
    public string Status { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CreatedByUserId { get; set; } = string.Empty;
    public decimal Subtotal { get; set; }
    public decimal Tax { get; set; }
    public decimal Total { get; set; }
    public string? ReceiptFileName { get; set; }
    public List<SaleItemDto> Items { get; set; } = [];
}
