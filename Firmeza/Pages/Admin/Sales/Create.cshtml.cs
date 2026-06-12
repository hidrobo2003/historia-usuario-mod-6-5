using System.Security.Claims;
using Firmeza.Data;
using Firmeza.Models;
using Firmeza.Services;
using Firmeza.ViewModels.Admin.Sales;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Firmeza.Pages.Admin.Sales;

public class CreateModel : PageModel
{
    private const decimal TaxRate = 0.19m;
    private readonly ApplicationDbContext _context;
    private readonly SaleReceiptService _receiptService;
    private readonly IWebHostEnvironment _environment;

    public CreateModel(ApplicationDbContext context, SaleReceiptService receiptService, IWebHostEnvironment environment)
    {
        _context = context;
        _receiptService = receiptService;
        _environment = environment;
    }

    [BindProperty]
    public SaleCreateViewModel Input { get; set; } = new();

    public IList<Customer> Customers { get; private set; } = [];
    public IList<Product> Products { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync()
    {
        await LoadLookupsAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await LoadLookupsAsync();

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            ModelState.AddModelError(string.Empty, "No se pudo identificar al usuario autenticado.");
            return Page();
        }

        if (!Input.CustomerId.HasValue)
        {
            ModelState.AddModelError(nameof(Input.CustomerId), "Seleccione un cliente válido.");
            return Page();
        }

        var customer = await _context.Customers.SingleOrDefaultAsync(x => x.Id == Input.CustomerId.Value && x.IsActive);
        if (customer is null)
        {
            ModelState.AddModelError(nameof(Input.CustomerId), "Seleccione un cliente válido.");
            return Page();
        }

        var validLines = Input.Items
            .Select((item, index) => new { item, index })
            .Where(x => x.item.ProductId.HasValue || x.item.Quantity.HasValue || x.item.Discount.HasValue)
            .ToList();

        if (validLines.Count == 0)
        {
            ModelState.AddModelError(string.Empty, "Agregue al menos un producto para registrar la venta.");
            return Page();
        }

        var sale = new Sale
        {
            Number = await GenerateSaleNumberAsync(),
            CustomerId = customer.Id,
            CreatedByUserId = userId,
            SaleDateUtc = DateTime.UtcNow,
            Status = SaleStatus.Confirmed,
            Customer = customer
        };

        decimal subtotal = 0m;
        var receiptItems = new List<SaleItem>();

        foreach (var line in validLines)
        {
            if (!line.item.ProductId.HasValue)
            {
                ModelState.AddModelError(string.Empty, $"La línea {line.index + 1} no tiene producto.");
                continue;
            }

            var product = await _context.Products.SingleOrDefaultAsync(x => x.Id == line.item.ProductId.Value);
            if (product is null || !product.IsActive)
            {
                ModelState.AddModelError(string.Empty, $"La línea {line.index + 1} apunta a un producto inválido.");
                continue;
            }

            var quantity = line.item.Quantity ?? 0m;
            if (quantity <= 0)
            {
                ModelState.AddModelError(string.Empty, $"La línea {line.index + 1} tiene una cantidad inválida.");
                continue;
            }

            if (product.Stock < quantity)
            {
                ModelState.AddModelError(string.Empty, $"No hay stock suficiente para {product.Name}.");
                continue;
            }

            var discount = line.item.Discount ?? 0m;
            if (discount < 0)
            {
                ModelState.AddModelError(string.Empty, $"El descuento de la línea {line.index + 1} no puede ser negativo.");
                continue;
            }

            var lineSubtotal = decimal.Round(product.UnitPrice * quantity, 2, MidpointRounding.AwayFromZero);
            if (discount > lineSubtotal)
            {
                ModelState.AddModelError(string.Empty, $"El descuento de la línea {line.index + 1} supera el valor de la línea.");
                continue;
            }

            product.Stock -= quantity;

            var item = new SaleItem
            {
                ProductId = product.Id,
                Product = product,
                Quantity = quantity,
                UnitPrice = product.UnitPrice,
                Discount = discount,
                LineTotal = decimal.Round(lineSubtotal - discount, 2, MidpointRounding.AwayFromZero)
            };

            receiptItems.Add(item);
            subtotal += item.LineTotal;
        }

        if (!ModelState.IsValid || receiptItems.Count == 0)
        {
            if (receiptItems.Count == 0 && ModelState.ErrorCount == 0)
            {
                ModelState.AddModelError(string.Empty, "No se encontraron líneas válidas para registrar la venta.");
            }

            return Page();
        }

        sale.Items = receiptItems;
        sale.Subtotal = decimal.Round(subtotal, 2, MidpointRounding.AwayFromZero);
        sale.Tax = decimal.Round(sale.Subtotal * TaxRate, 2, MidpointRounding.AwayFromZero);
        sale.Total = sale.Subtotal + sale.Tax;

        var receiptFileName = string.Empty;
        try
        {
            receiptFileName = await _receiptService.GenerateAsync(sale);
            sale.ReceiptFileName = receiptFileName;

            _context.Sales.Add(sale);
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            if (!string.IsNullOrWhiteSpace(receiptFileName))
            {
                var receiptPath = Path.Combine(_environment.WebRootPath, "recibos", receiptFileName);
                if (System.IO.File.Exists(receiptPath))
                {
                    System.IO.File.Delete(receiptPath);
                }
            }

            ModelState.AddModelError(string.Empty, $"No se pudo registrar la venta: {ex.Message}");
            return Page();
        }

        return RedirectToPage("./Index");
    }

    private async Task LoadLookupsAsync()
    {
        Customers = await _context.Customers
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.BusinessName)
            .ToListAsync();

        Products = await _context.Products
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.Name)
            .ToListAsync();

        if (Input.Items.Count == 0)
        {
            Input.Items.Add(new SaleCreateLineViewModel());
        }
    }

    private async Task<string> GenerateSaleNumberAsync()
    {
        string number;
        do
        {
            number = $"V-{DateTime.UtcNow:yyyyMMddHHmmssfff}";
            await Task.Delay(1);
        }
        while (await _context.Sales.AnyAsync(x => x.Number == number));

        return number;
    }
}
