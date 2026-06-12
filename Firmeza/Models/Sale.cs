using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Firmeza.Models;

public class Sale
{
    public int Id { get; set; }

    [Required]
    [StringLength(30)]
    public string Number { get; set; } = string.Empty;

    public DateTime SaleDateUtc { get; set; } = DateTime.UtcNow;

    public SaleStatus Status { get; set; } = SaleStatus.Draft;

    public int CustomerId { get; set; }

    [ForeignKey(nameof(CustomerId))]
    public Customer Customer { get; set; } = null!;

    public string CreatedByUserId { get; set; } = string.Empty;

    [ForeignKey(nameof(CreatedByUserId))]
    public ApplicationUser CreatedByUser { get; set; } = null!;

    [StringLength(260)]
    public string? ReceiptFileName { get; set; }

    [Range(typeof(decimal), "0", "999999999999.99")]
    public decimal Subtotal { get; set; }

    [Range(typeof(decimal), "0", "999999999999.99")]
    public decimal Tax { get; set; }

    [Range(typeof(decimal), "0", "999999999999.99")]
    public decimal Total { get; set; }

    public ICollection<SaleItem> Items { get; set; } = new List<SaleItem>();
}
