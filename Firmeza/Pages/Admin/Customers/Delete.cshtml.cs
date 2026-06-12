using Firmeza.Data;
using Firmeza.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Firmeza.Pages.Admin.Customers;

public class DeleteModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public DeleteModel(ApplicationDbContext context)
    {
        _context = context;
    }

    [BindProperty]
    public int ItemId { get; set; }

    public Customer? Item { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        Item = await _context.Customers.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (Item is null)
        {
            return NotFound();
        }

        ItemId = Item.Id;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var customer = await _context.Customers.FindAsync(ItemId);
        if (customer is null)
        {
            return NotFound();
        }

        _context.Customers.Remove(customer);
        await _context.SaveChangesAsync();

        return RedirectToPage("./Index");
    }
}
