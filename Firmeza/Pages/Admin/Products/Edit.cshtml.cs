using Firmeza.Data;
using Firmeza.Models;
using Firmeza.ViewModels.Admin.Products;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Firmeza.Pages.Admin.Products;

public class EditModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public EditModel(ApplicationDbContext context)
    {
        _context = context;
    }

    [BindProperty]
    public ProductFormViewModel Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var product = await _context.Products.FindAsync(id);
        if (product is null)
        {
            return NotFound();
        }

        Input = new ProductFormViewModel
        {
            Id = product.Id,
            Sku = product.Sku,
            Name = product.Name,
            Description = product.Description,
            UnitPrice = product.UnitPrice,
            Stock = product.Stock,
            IsActive = product.IsActive
        };

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var product = await _context.Products.FirstOrDefaultAsync(x => x.Id == Input.Id);
        if (product is null)
        {
            return NotFound();
        }

        var duplicateSku = await _context.Products.AnyAsync(x => x.Sku == Input.Sku && x.Id != Input.Id);
        if (duplicateSku)
        {
            ModelState.AddModelError(string.Empty, "Ya existe otro producto con ese SKU.");
            return Page();
        }

        product.Sku = Input.Sku;
        product.Name = Input.Name;
        product.Description = Input.Description;
        product.UnitPrice = Input.UnitPrice;
        product.Stock = Input.Stock;
        product.IsActive = Input.IsActive;

        await _context.SaveChangesAsync();

        return RedirectToPage("./Index");
    }
}
