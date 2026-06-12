using Firmeza.Data;
using Firmeza.Models;
using Firmeza.ViewModels.Admin.Customers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Npgsql.EntityFrameworkCore.PostgreSQL;

namespace Firmeza.Pages.Admin.Customers;

public class IndexModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public IndexModel(ApplicationDbContext context)
    {
        _context = context;
    }

    [BindProperty(SupportsGet = true)]
    public CustomerFilterViewModel Filter { get; set; } = new();

    public IList<Customer> Items { get; private set; } = [];

    public async Task OnGetAsync()
    {
        var query = _context.Customers.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(Filter.SearchTerm))
        {
            var term = Filter.SearchTerm.Trim();
            query = query.Where(x =>
                EF.Functions.ILike(x.BusinessName, $"%{term}%") ||
                EF.Functions.ILike(x.DocumentNumber, $"%{term}%") ||
                (x.ContactName != null && EF.Functions.ILike(x.ContactName, $"%{term}%")));
        }

        if (Filter.IsActive.HasValue)
        {
            query = query.Where(x => x.IsActive == Filter.IsActive.Value);
        }

        Items = await query
            .OrderBy(x => x.BusinessName)
            .ToListAsync();
    }
}
