using Firmeza.Data;
using Firmeza.Models;
using Firmeza.ViewModels.Admin.Products;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Firmeza.Pages.Admin.Products;

public class CreateModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public CreateModel(ApplicationDbContext context)
    {
        _context = context;
    }

    [BindProperty]
    public ProductFormViewModel Input { get; set; } = new();

    public IActionResult OnGet()
    {
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var exists = await _context.Products.AnyAsync(x => x.Sku == Input.Sku);
        if (exists)
        {
            ModelState.AddModelError(string.Empty, "Ya existe un producto con ese SKU.");
            return Page();
        }

        var product = new Product
        {
            Sku = Input.Sku,
            Name = Input.Name,
            Description = Input.Description,
            UnitPrice = Input.UnitPrice,
            Stock = Input.Stock,
            IsActive = Input.IsActive
        };

        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        return RedirectToPage("./Index");
    }
}
