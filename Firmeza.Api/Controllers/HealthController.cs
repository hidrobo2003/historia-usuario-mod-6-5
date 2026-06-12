using Firmeza.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Firmeza.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public HealthController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet("database")]
    public async Task<ActionResult<object>> Database()
    {
        var response = new
        {
            Connected = await _context.Database.CanConnectAsync(),
            Products = await _context.Products.CountAsync(),
            Customers = await _context.Customers.CountAsync(),
            Sales = await _context.Sales.CountAsync()
        };

        return Ok(response);
    }
}
