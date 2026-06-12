namespace Firmeza.Api.Contracts.Customers;

public class CustomerDto
{
    public int Id { get; set; }
    public string DocumentNumber { get; set; } = string.Empty;
    public string BusinessName { get; set; } = string.Empty;
    public string? ContactName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public int? Age { get; set; }
    public bool IsActive { get; set; }
    public string? ApplicationUserId { get; set; }
}
