using Firmeza.Data;
using Firmeza.Models;
using Firmeza.ViewModels.Admin.Sales;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Npgsql.EntityFrameworkCore.PostgreSQL;

namespace Firmeza.Pages.Admin.Sales;

public class IndexModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public IndexModel(ApplicationDbContext context)
    {
        _context = context;
    }

    [BindProperty(SupportsGet = true)]
    public string? SearchTerm { get; set; }

    [BindProperty(SupportsGet = true)]
    public SaleStatus? Status { get; set; }

    public IList<SaleListItemViewModel> Items { get; private set; } = [];
    public int TotalSales { get; private set; }
    public decimal TotalAmount { get; private set; }

    public async Task OnGetAsync()
    {
        var query = _context.Sales
            .AsNoTracking()
            .Include(x => x.Customer)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(SearchTerm))
        {
            var term = SearchTerm.Trim();
            query = query.Where(x =>
                EF.Functions.ILike(x.Number, $"%{term}%") ||
                EF.Functions.ILike(x.Customer.BusinessName, $"%{term}%"));
        }

        if (Status.HasValue)
        {
            query = query.Where(x => x.Status == Status.Value);
        }

        var data = await query
            .OrderByDescending(x => x.SaleDateUtc)
            .Select(x => new SaleListItemViewModel
            {
                Id = x.Id,
                Number = x.Number,
                CustomerName = x.Customer.BusinessName,
                SaleDateUtc = x.SaleDateUtc,
                Status = x.Status.ToString(),
                Total = x.Total,
                ReceiptFileName = x.ReceiptFileName
            })
            .ToListAsync();

        Items = data;
        TotalSales = data.Count;
        TotalAmount = data.Sum(x => x.Total);
    }
}
