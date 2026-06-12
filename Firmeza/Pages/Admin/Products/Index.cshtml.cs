using Firmeza.Data;
using Firmeza.Models;
using Firmeza.ViewModels.Admin.Products;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Npgsql.EntityFrameworkCore.PostgreSQL;

namespace Firmeza.Pages.Admin.Products;

public class IndexModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public IndexModel(ApplicationDbContext context)
    {
        _context = context;
    }

    [BindProperty(SupportsGet = true)]
    public ProductFilterViewModel Filter { get; set; } = new();

    public IList<Product> Items { get; private set; } = [];

    public async Task OnGetAsync()
    {
        var query = _context.Products.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(Filter.SearchTerm))
        {
            var term = Filter.SearchTerm.Trim();
            query = query.Where(x =>
                EF.Functions.ILike(x.Name, $"%{term}%") ||
                EF.Functions.ILike(x.Sku, $"%{term}%"));
        }

        if (Filter.IsActive.HasValue)
        {
            query = query.Where(x => x.IsActive == Filter.IsActive.Value);
        }

        Items = await query
            .OrderBy(x => x.Name)
            .ToListAsync();
    }
}
