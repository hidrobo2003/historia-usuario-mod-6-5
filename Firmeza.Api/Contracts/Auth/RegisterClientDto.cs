using System.ComponentModel.DataAnnotations;

namespace Firmeza.Api.Contracts.Auth;

public class RegisterClientDto
{
    [Required]
    [StringLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string DocumentNumber { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string BusinessName { get; set; } = string.Empty;

    [StringLength(30)]
    public string? Phone { get; set; }
}
