using AutoMapper;
using Firmeza.Api.Contracts.Customers;
using Firmeza.Api.Services;
using Firmeza.Data;
using Firmeza.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Firmeza.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "AdministratorOnly")]
public class CustomersController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IMapper _mapper;
    private readonly IEmailSender _emailSender;

    public CustomersController(ApplicationDbContext context, IMapper mapper, IEmailSender emailSender)
    {
        _context = context;
        _mapper = mapper;
        _emailSender = emailSender;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<CustomerDto>>> GetAll([FromQuery] string? search = null, [FromQuery] bool? active = null)
    {
        var query = _context.Customers.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(x =>
                x.BusinessName.ToLower().Contains(term) ||
                x.DocumentNumber.ToLower().Contains(term) ||
                (x.ContactName != null && x.ContactName.ToLower().Contains(term)));
        }

        if (active.HasValue)
        {
            query = query.Where(x => x.IsActive == active.Value);
        }

        var customers = await query
            .OrderBy(x => x.BusinessName)
            .ToListAsync();

        return Ok(_mapper.Map<IEnumerable<CustomerDto>>(customers));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CustomerDto>> GetById(int id)
    {
        var customer = await _context.Customers.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
        if (customer is null)
        {
            return NotFound();
        }

        return Ok(_mapper.Map<CustomerDto>(customer));
    }

    [HttpPost]
    public async Task<ActionResult<CustomerDto>> Create([FromBody] CustomerCreateDto dto)
    {
        if (await _context.Customers.AnyAsync(x => x.DocumentNumber == dto.DocumentNumber))
        {
            return Conflict(new { message = "Ya existe un cliente con ese documento." });
        }

        var customer = _mapper.Map<Customer>(dto);
        _context.Customers.Add(customer);
        await _context.SaveChangesAsync();

        if (!string.IsNullOrWhiteSpace(customer.Email))
        {
            await _emailSender.SendAsync(
                customer.Email,
                "Registro completado",
                $"<p>Hola {customer.BusinessName}, tu registro en Firmeza fue completado.</p>");
        }

        var response = _mapper.Map<CustomerDto>(customer);
        return CreatedAtAction(nameof(GetById), new { id = customer.Id }, response);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] CustomerUpdateDto dto)
    {
        var customer = await _context.Customers.SingleOrDefaultAsync(x => x.Id == id);
        if (customer is null)
        {
            return NotFound();
        }

        var duplicate = await _context.Customers.AnyAsync(x => x.Id != id && x.DocumentNumber == dto.DocumentNumber);
        if (duplicate)
        {
            return Conflict(new { message = "Ya existe otro cliente con ese documento." });
        }

        _mapper.Map(dto, customer);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var customer = await _context.Customers.SingleOrDefaultAsync(x => x.Id == id);
        if (customer is null)
        {
            return NotFound();
        }

        _context.Customers.Remove(customer);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}
