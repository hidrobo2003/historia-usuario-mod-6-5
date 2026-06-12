using Firmeza.Api.Contracts.Auth;
using Firmeza.Api.Services;
using Firmeza.Data;
using Firmeza.Models;
using Firmeza.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Firmeza.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _context;
    private readonly ITokenService _tokenService;
    private readonly IEmailSender _emailSender;

    public AuthController(
        UserManager<ApplicationUser> userManager,
        ApplicationDbContext context,
        ITokenService tokenService,
        IEmailSender emailSender)
    {
        _userManager = userManager;
        _context = context;
        _tokenService = tokenService;
        _emailSender = emailSender;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthTokenResponseDto>> Login([FromBody] LoginRequestDto dto)
    {
        var user = await _userManager.FindByEmailAsync(dto.Email)
            ?? await _userManager.FindByNameAsync(dto.Email);

        if (user is null || !await _userManager.CheckPasswordAsync(user, dto.Password))
        {
            return Unauthorized(new { message = "Credenciales inválidas." });
        }

        var roles = await _userManager.GetRolesAsync(user);
        var registeredCustomer = await _context.Customers.AsNoTracking()
            .SingleOrDefaultAsync(x => x.ApplicationUserId == user.Id);
        var (token, expiresAtUtc) = _tokenService.CreateToken(user, roles);

        return Ok(new AuthTokenResponseDto
        {
            AccessToken = token,
            ExpiresAtUtc = expiresAtUtc,
            UserId = user.Id,
            CustomerId = registeredCustomer?.Id ?? 0,
            Email = user.Email ?? string.Empty,
            FullName = user.FullName,
            Roles = roles
        });
    }

    [HttpPost("register-client")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthTokenResponseDto>> RegisterClient([FromBody] RegisterClientDto dto)
    {
        if (await _userManager.FindByEmailAsync(dto.Email) is not null)
        {
            return Conflict(new { message = "Ya existe un usuario con ese correo." });
        }

        if (await _context.Customers.AnyAsync(x => x.DocumentNumber == dto.DocumentNumber))
        {
            return Conflict(new { message = "Ya existe un cliente con ese documento." });
        }

        var user = new ApplicationUser
        {
            UserName = dto.Email,
            Email = dto.Email,
            FullName = dto.FullName,
            EmailConfirmed = true
        };

        var createResult = await _userManager.CreateAsync(user, dto.Password);
        if (!createResult.Succeeded)
        {
            return BadRequest(new { errors = createResult.Errors.Select(x => x.Description) });
        }

        await _userManager.AddToRoleAsync(user, RoleNames.Cliente);

        var customer = new Customer
        {
            ApplicationUserId = user.Id,
            DocumentNumber = dto.DocumentNumber,
            BusinessName = dto.BusinessName,
            ContactName = dto.FullName,
            Email = dto.Email,
            Phone = dto.Phone,
            IsActive = true
        };

        _context.Customers.Add(customer);
        await _context.SaveChangesAsync();

        await _emailSender.SendAsync(
            dto.Email,
            "Registro en Firmeza",
            $"<p>Hola {dto.FullName}, tu registro fue completado correctamente.</p>");

        var roles = await _userManager.GetRolesAsync(user);
        var registeredCustomer = await _context.Customers.AsNoTracking()
            .SingleOrDefaultAsync(x => x.ApplicationUserId == user.Id);
        var (token, expiresAtUtc) = _tokenService.CreateToken(user, roles);

        return Ok(new AuthTokenResponseDto
        {
            AccessToken = token,
            ExpiresAtUtc = expiresAtUtc,
            UserId = user.Id,
            CustomerId = registeredCustomer?.Id ?? 0,
            Email = user.Email ?? string.Empty,
            FullName = user.FullName,
            Roles = roles
        });
    }
}
