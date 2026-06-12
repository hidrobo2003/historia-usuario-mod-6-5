using System.ComponentModel.DataAnnotations;

namespace Firmeza.ViewModels.Admin.Customers;

public class CustomerFormViewModel
{
    public int Id { get; set; }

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

    [StringLength(3)]
    public string? AgeText { get; set; }

    public bool IsActive { get; set; } = true;
}
