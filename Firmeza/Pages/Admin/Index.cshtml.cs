using Firmeza.Data;
using Firmeza.ViewModels.Admin;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Firmeza.Pages.Admin;

public class IndexModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public IndexModel(ApplicationDbContext context)
    {
        _context = context;
    }

    public DashboardViewModel Dashboard { get; private set; } = new();

    public async Task OnGetAsync()
    {
        Dashboard.ProductCount = await _context.Products.CountAsync();
        Dashboard.CustomerCount = await _context.Customers.CountAsync();
        Dashboard.SaleCount = await _context.Sales.CountAsync();
    }
}
