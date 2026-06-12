namespace Firmeza.ViewModels.Admin.Sales;

public class SaleCreateViewModel
{
    public int? CustomerId { get; set; }

    public List<SaleCreateLineViewModel> Items { get; set; } = [new()];
}
