using AutoMapper;
using Firmeza.Api.Contracts.Sales;
using Firmeza.Api.Services;
using Firmeza.Data;
using Firmeza.Models;
using Firmeza.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Firmeza.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SalesController : ControllerBase
{
    private const decimal TaxRate = 0.19m;
    private readonly ApplicationDbContext _context;
    private readonly IMapper _mapper;
    private readonly SaleReceiptService _receiptService;
    private readonly IEmailSender _emailSender;
    private readonly IWebHostEnvironment _environment;

    public SalesController(
        ApplicationDbContext context,
        IMapper mapper,
        SaleReceiptService receiptService,
        IEmailSender emailSender,
        IWebHostEnvironment environment)
    {
        _context = context;
        _mapper = mapper;
        _receiptService = receiptService;
        _emailSender = emailSender;
        _environment = environment;
    }

    [HttpGet]
    [Authorize(Policy = "ClientOrAdmin")]
    public async Task<ActionResult<IEnumerable<SaleDto>>> GetAll([FromQuery] string? search = null, [FromQuery] SaleStatus? status = null)
    {
        var query = _context.Sales
            .AsNoTracking()
            .Include(x => x.Customer)
            .Include(x => x.Items)
                .ThenInclude(x => x.Product)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(x =>
                x.Number.ToLower().Contains(term) ||
                x.Customer.BusinessName.ToLower().Contains(term));
        }

        if (status.HasValue)
        {
            query = query.Where(x => x.Status == status.Value);
        }

        var sales = await query
            .OrderByDescending(x => x.SaleDateUtc)
            .ToListAsync();

        return Ok(_mapper.Map<IEnumerable<SaleDto>>(sales));
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = "ClientOrAdmin")]
    public async Task<ActionResult<SaleDto>> GetById(int id)
    {
        var sale = await _context.Sales
            .AsNoTracking()
            .Include(x => x.Customer)
            .Include(x => x.Items)
                .ThenInclude(x => x.Product)
            .SingleOrDefaultAsync(x => x.Id == id);

        if (sale is null)
        {
            return NotFound();
        }

        return Ok(_mapper.Map<SaleDto>(sale));
    }

    [HttpPost]
    [Authorize(Policy = "ClientOrAdmin")]
    public async Task<ActionResult<SaleDto>> Create([FromBody] SaleCreateDto dto)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var sale = await BuildSaleAsync(dto, userId);
        if (sale is null)
        {
            return BadRequest(ModelState);
        }

        _context.Sales.Add(sale);
        await _context.SaveChangesAsync();

        sale.ReceiptFileName = await _receiptService.GenerateAsync(sale);
        await _context.SaveChangesAsync();

        if (!string.IsNullOrWhiteSpace(sale.Customer.Email))
        {
            await _emailSender.SendAsync(
                sale.Customer.Email,
                $"Confirmación de venta {sale.Number}",
                $"<p>Su venta {sale.Number} ha sido registrada por un total de {sale.Total:N2}.</p>");
        }

        var response = _mapper.Map<SaleDto>(sale);
        return CreatedAtAction(nameof(GetById), new { id = sale.Id }, response);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = "AdministratorOnly")]
    public async Task<IActionResult> Update(int id, [FromBody] SaleUpdateDto dto)
    {
        var sale = await _context.Sales
            .Include(x => x.Customer)
            .Include(x => x.Items)
                .ThenInclude(x => x.Product)
            .SingleOrDefaultAsync(x => x.Id == id);

        if (sale is null)
        {
            return NotFound();
        }

        if (!Enum.TryParse<SaleStatus>(dto.Status, true, out var status))
        {
            return BadRequest(new { message = "Estado de venta inválido." });
        }

        RestoreStock(sale.Items);
        _context.SaleItems.RemoveRange(sale.Items);
        sale.Items.Clear();

        var rebuilt = await BuildSaleAsync(new SaleCreateDto
        {
            CustomerId = dto.CustomerId,
            Items = dto.Items
        }, sale.CreatedByUserId);

        if (rebuilt is null)
        {
            return BadRequest(ModelState);
        }

        sale.CustomerId = rebuilt.CustomerId;
        sale.Customer = rebuilt.Customer;
        sale.SaleDateUtc = DateTime.UtcNow;
        sale.Status = status;
        sale.Subtotal = rebuilt.Subtotal;
        sale.Tax = rebuilt.Tax;
        sale.Total = rebuilt.Total;
        sale.Items = rebuilt.Items;
        foreach (var item in sale.Items)
        {
            item.Sale = sale;
        }
        sale.ReceiptFileName = await _receiptService.GenerateAsync(sale);

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "AdministratorOnly")]
    public async Task<IActionResult> Delete(int id)
    {
        var sale = await _context.Sales
            .Include(x => x.Items)
            .SingleOrDefaultAsync(x => x.Id == id);

        if (sale is null)
        {
            return NotFound();
        }

        RestoreStock(sale.Items);
        _context.Sales.Remove(sale);
        await _context.SaveChangesAsync();
        DeleteReceiptIfExists(sale.ReceiptFileName);
        return NoContent();
    }

    private async Task<Sale?> BuildSaleAsync(SaleCreateDto dto, string createdByUserId)
    {
        var customer = await _context.Customers.SingleOrDefaultAsync(x => x.Id == dto.CustomerId && x.IsActive);
        if (customer is null)
        {
            ModelState.AddModelError(nameof(dto.CustomerId), "Cliente inválido.");
            return null;
        }

        var sale = new Sale
        {
            Number = await GenerateSaleNumberAsync(),
            CustomerId = customer.Id,
            Customer = customer
        };

        sale.CustomerId = customer.Id;
        sale.Customer = customer;

        decimal subtotal = 0m;
        var items = new List<SaleItem>();

        foreach (var item in dto.Items)
        {
            var product = await _context.Products.SingleOrDefaultAsync(x => x.Id == item.ProductId && x.IsActive);
            if (product is null)
            {
                ModelState.AddModelError(string.Empty, $"Producto inválido: {item.ProductId}");
                return null;
            }

            if (item.Quantity <= 0)
            {
                ModelState.AddModelError(string.Empty, "La cantidad debe ser mayor que cero.");
                return null;
            }

            if (product.Stock < item.Quantity)
            {
                ModelState.AddModelError(string.Empty, $"No hay stock suficiente para {product.Name}.");
                return null;
            }

            if (item.Discount > product.UnitPrice * item.Quantity)
            {
                ModelState.AddModelError(string.Empty, $"El descuento supera el valor de la línea para {product.Name}.");
                return null;
            }

            product.Stock -= item.Quantity;

            var saleItem = new SaleItem
            {
                ProductId = product.Id,
                Product = product,
                Sale = sale,
                Quantity = item.Quantity,
                UnitPrice = product.UnitPrice,
                Discount = item.Discount,
                LineTotal = decimal.Round((product.UnitPrice * item.Quantity) - item.Discount, 2, MidpointRounding.AwayFromZero)
            };

            items.Add(saleItem);
            subtotal += saleItem.LineTotal;
        }

        sale.Items = items;
        sale.Subtotal = decimal.Round(subtotal, 2, MidpointRounding.AwayFromZero);
        sale.Tax = decimal.Round(sale.Subtotal * TaxRate, 2, MidpointRounding.AwayFromZero);
        sale.Total = sale.Subtotal + sale.Tax;
        sale.SaleDateUtc = DateTime.UtcNow;
        sale.Status = SaleStatus.Confirmed;
        sale.CreatedByUserId = createdByUserId;

        return sale;
    }

    private async Task<string> GenerateSaleNumberAsync()
    {
        string number;
        do
        {
            number = $"API-{DateTime.UtcNow:yyyyMMddHHmmssfff}";
            await Task.Delay(1);
        }
        while (await _context.Sales.AnyAsync(x => x.Number == number));

        return number;
    }

    private void RestoreStock(IEnumerable<SaleItem> items)
    {
        foreach (var item in items)
        {
            if (item.Product is not null)
            {
                item.Product.Stock += item.Quantity;
            }
        }
    }

    private void DeleteReceiptIfExists(string? receiptFileName)
    {
        if (string.IsNullOrWhiteSpace(receiptFileName))
        {
            return;
        }

        var webRootPath = _environment.WebRootPath;
        var receiptPath = Path.Combine(webRootPath, "recibos", receiptFileName);
        if (System.IO.File.Exists(receiptPath))
        {
            System.IO.File.Delete(receiptPath);
        }
    }
}
