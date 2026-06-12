using System.ComponentModel.DataAnnotations;

namespace Firmeza.Api.Contracts.Customers;

public class CustomerCreateDto
{
    [Required]
    [StringLength(50)]
    public string DocumentNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string BusinessName { get; set; } = string.Empty;

    [StringLength(150)]
    public string? ContactName { get; set; }

    [EmailAddress]
    [StringLength(100)]
    public string? Email { get; set; }

    [StringLength(30)]
    public string? Phone { get; set; }

    [StringLength(250)]
    public string? Address { get; set; }

    [Range(0, 120)]
    public int? Age { get; set; }

    public bool IsActive { get; set; } = true;
}
