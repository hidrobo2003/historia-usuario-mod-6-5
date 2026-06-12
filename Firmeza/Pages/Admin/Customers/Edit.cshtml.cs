using Firmeza.Data;
using Firmeza.Models;
using Firmeza.ViewModels.Admin.Customers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Data.Common;

namespace Firmeza.Pages.Admin.Customers;

public class EditModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public EditModel(ApplicationDbContext context)
    {
        _context = context;
    }

    [BindProperty]
    public CustomerFormViewModel Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var customer = await _context.Customers.FindAsync(id);
        if (customer is null)
        {
            return NotFound();
        }

        Input = new CustomerFormViewModel
        {
            Id = customer.Id,
            DocumentNumber = customer.DocumentNumber,
            BusinessName = customer.BusinessName,
            ContactName = customer.ContactName,
            Email = customer.Email,
            Phone = customer.Phone,
            Address = customer.Address,
            AgeText = customer.Age?.ToString(),
            IsActive = customer.IsActive
        };

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            ModelState.AddModelError(string.Empty, "Revise los campos marcados e intente nuevamente.");
            return Page();
        }

        int? age = null;
        if (!string.IsNullOrWhiteSpace(Input.AgeText))
        {
            try
            {
                age = int.Parse(Input.AgeText);
                if (age is < 0 or > 120)
                {
                    ModelState.AddModelError(nameof(Input.AgeText), "La edad debe estar entre 0 y 120.");
                    return Page();
                }
            }
            catch (Exception)
            {
                ModelState.AddModelError(nameof(Input.AgeText), "La edad debe ser un número entero válido.");
                return Page();
            }
        }

        var customer = await _context.Customers.FirstOrDefaultAsync(x => x.Id == Input.Id);
        if (customer is null)
        {
            return NotFound();
        }

        var duplicateDocument = await _context.Customers.AnyAsync(x => x.DocumentNumber == Input.DocumentNumber && x.Id != Input.Id);
        if (duplicateDocument)
        {
            ModelState.AddModelError(string.Empty, "Ya existe otro cliente con ese documento.");
            return Page();
        }

        customer.DocumentNumber = Input.DocumentNumber;
        customer.BusinessName = Input.BusinessName;
        customer.ContactName = Input.ContactName;
        customer.Email = Input.Email;
        customer.Phone = Input.Phone;
        customer.Address = Input.Address;
        customer.Age = age;
        customer.IsActive = Input.IsActive;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(string.Empty, "No se pudo actualizar el cliente. Verifique los datos e intente nuevamente.");
            return Page();
        }
        catch (Exception)
        {
            ModelState.AddModelError(string.Empty, "Ocurrió un error inesperado al actualizar el cliente.");
            return Page();
        }

        return RedirectToPage("./Index");
    }
}
