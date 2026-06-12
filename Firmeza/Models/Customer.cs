using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Firmeza.Models;

public class Customer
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

    [StringLength(100)]
    [EmailAddress]
    public string? Email { get; set; }

    [StringLength(30)]
    public string? Phone { get; set; }

    [StringLength(250)]
    public string? Address { get; set; }

    [Range(0, 120)]
    public int? Age { get; set; }

    public bool IsActive { get; set; } = true;

    public string? ApplicationUserId { get; set; }

    [ForeignKey(nameof(ApplicationUserId))]
    public ApplicationUser? ApplicationUser { get; set; }

    public ICollection<Sale> Sales { get; set; } = new List<Sale>();
}
