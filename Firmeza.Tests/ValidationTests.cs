using System.ComponentModel.DataAnnotations;
using Firmeza.Api.Contracts.Auth;
using Firmeza.Api.Contracts.Customers;
using Firmeza.Api.Contracts.Products;
using Firmeza.Api.Contracts.Sales;
using Firmeza.Models;

namespace Firmeza.Tests;

public class ValidationTests
{
    [Fact]
    public void ProductCreateDto_IsValid_WhenValuesAreWithinRange()
    {
        var dto = new ProductCreateDto
        {
            Sku = "SKU-001",
            Name = "Cemento",
            UnitPrice = 25m,
            Stock = 10m,
            IsActive = true
        };

        AssertValid(dto);
    }

    [Fact]
    public void CustomerCreateDto_IsValid_WhenEmailAndAgeAreCorrect()
    {
        var dto = new CustomerCreateDto
        {
            DocumentNumber = "900123456",
            BusinessName = "Ferreteria Central",
            ContactName = "Maria Perez",
            Email = "cliente@firmeza.local",
            Phone = "3001234567",
            Address = "Calle 123",
            Age = 35,
            IsActive = true
        };

        AssertValid(dto);
    }

    [Fact]
    public void SaleCreateDto_RequiresAtLeastOneItem()
    {
        var dto = new SaleCreateDto
        {
            CustomerId = 1,
            Items = []
        };

        AssertInvalid(dto);
    }

    [Fact]
    public void SaleCreateItemDto_AllowsDecimalQuantity()
    {
        var dto = new SaleCreateItemDto
        {
            ProductId = 1,
            Quantity = 1.5m,
            Discount = 0m
        };

        AssertValid(dto);
    }

    [Fact]
    public void ApplicationUser_RequiresFullName()
    {
        var user = new ApplicationUser
        {
            UserName = "user@firmeza.local",
            Email = "user@firmeza.local"
        };

        AssertInvalid(user);
    }

    [Fact]
    public void RegisterClientDto_RequiresPasswordAndEmail()
    {
        var dto = new RegisterClientDto
        {
            FullName = "Cliente Uno",
            DocumentNumber = "123456789",
            BusinessName = "Cliente Uno SAS"
        };

        AssertInvalid(dto);
    }

    private static void AssertValid(object instance)
    {
        var results = new List<ValidationResult>();
        var valid = Validator.TryValidateObject(instance, new ValidationContext(instance), results, validateAllProperties: true);

        Assert.True(valid, string.Join(" | ", results.Select(x => x.ErrorMessage)));
    }

    private static void AssertInvalid(object instance)
    {
        var results = new List<ValidationResult>();
        var valid = Validator.TryValidateObject(instance, new ValidationContext(instance), results, validateAllProperties: true);

        Assert.False(valid);
        Assert.NotEmpty(results);
    }
}
