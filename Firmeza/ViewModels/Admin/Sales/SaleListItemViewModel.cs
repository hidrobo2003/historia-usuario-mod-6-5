namespace Firmeza.ViewModels.Admin.Sales;

public class SaleListItemViewModel
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public DateTime SaleDateUtc { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal Total { get; set; }
    public string? ReceiptFileName { get; set; }
}
