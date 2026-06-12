using Firmeza.Data;
using Firmeza.Models;
using Firmeza.ViewModels.Admin.Customers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Data.Common;

namespace Firmeza.Pages.Admin.Customers;

public class CreateModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public CreateModel(ApplicationDbContext context)
    {
        _context = context;
    }

    [BindProperty]
    public CustomerFormViewModel Input { get; set; } = new();

    public IActionResult OnGet()
    {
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

        var duplicate = await _context.Customers.AnyAsync(x => x.DocumentNumber == Input.DocumentNumber);
        if (duplicate)
        {
            ModelState.AddModelError(string.Empty, "Ya existe un cliente con ese documento.");
            return Page();
        }

        var customer = new Customer
        {
            DocumentNumber = Input.DocumentNumber,
            BusinessName = Input.BusinessName,
            ContactName = Input.ContactName,
            Email = Input.Email,
            Phone = Input.Phone,
            Address = Input.Address,
            Age = age,
            IsActive = Input.IsActive
        };

        _context.Customers.Add(customer);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(string.Empty, "No se pudo guardar el cliente. Verifique los datos e intente nuevamente.");
            return Page();
        }
        catch (Exception)
        {
            ModelState.AddModelError(string.Empty, "Ocurrió un error inesperado al guardar el cliente.");
            return Page();
        }

        return RedirectToPage("./Index");
    }
}
