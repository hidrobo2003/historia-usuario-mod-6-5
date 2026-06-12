using System.ComponentModel.DataAnnotations;
using Firmeza.Api.Contracts.Sales;

namespace Firmeza.Tests;

public class SaleCreateItemDtoTests
{
    [Fact]
    public void Validate_DoesNotThrow_ForDecimalQuantity()
    {
        var dto = new SaleCreateItemDto
        {
            ProductId = 1,
            Quantity = 1.5m,
            Discount = 0m
        };

        var results = new List<ValidationResult>();
        var valid = Validator.TryValidateObject(dto, new ValidationContext(dto), results, validateAllProperties: true);

        Assert.True(valid, string.Join(" | ", results.Select(r => r.ErrorMessage)));
    }
}
