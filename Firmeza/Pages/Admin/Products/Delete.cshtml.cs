using Firmeza.Data;
using Firmeza.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Firmeza.Pages.Admin.Products;

public class DeleteModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public DeleteModel(ApplicationDbContext context)
    {
        _context = context;
    }

    [BindProperty]
    public int ItemId { get; set; }

    public Product? Item { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        Item = await _context.Products.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (Item is null)
        {
            return NotFound();
        }

        ItemId = Item.Id;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var product = await _context.Products.FindAsync(ItemId);
        if (product is null)
        {
            return NotFound();
        }

        _context.Products.Remove(product);
        await _context.SaveChangesAsync();

        return RedirectToPage("./Index");
    }
}
