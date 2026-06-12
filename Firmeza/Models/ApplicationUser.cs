using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace Firmeza.Models;

public class ApplicationUser : IdentityUser
{
    [Required]
    [StringLength(150)]
    public string FullName { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
