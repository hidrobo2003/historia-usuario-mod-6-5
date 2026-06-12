using AutoMapper;
using Firmeza.Api.Contracts.Sales;
using Firmeza.Api.Infrastructure;
using Firmeza.Models;

namespace Firmeza.Tests;

public class ApiMappingProfileTests
{
    private readonly IMapper _mapper;

    public ApiMappingProfileTests()
    {
        var configuration = new MapperConfiguration(cfg => cfg.AddProfile<ApiMappingProfile>());
        _mapper = configuration.CreateMapper();
    }

    [Fact]
    public void MapsSaleToSaleDto_WithNestedCustomerAndItems()
    {
        var sale = new Sale
        {
            Id = 7,
            Number = "VTA-001",
            SaleDateUtc = new DateTime(2026, 6, 11, 12, 30, 0, DateTimeKind.Utc),
            Status = SaleStatus.Confirmed,
            CustomerId = 3,
            Customer = new Customer
            {
                Id = 3,
                BusinessName = "Ferreteria Central"
            },
            CreatedByUserId = "user-1",
            CreatedByUser = new ApplicationUser
            {
                Id = "user-1",
                FullName = "Administrador"
            },
            Subtotal = 100m,
            Tax = 19m,
            Total = 119m,
            Items =
            [
                new SaleItem
                {
                    Id = 1,
                    ProductId = 9,
                    Product = new Product
                    {
                        Id = 9,
                        Name = "Cemento",
                        Sku = "SKU-001"
                    },
                    Quantity = 2m,
                    UnitPrice = 50m,
                    Discount = 0m,
                    LineTotal = 100m
                }
            ]
        };

        var dto = _mapper.Map<SaleDto>(sale);

        Assert.Equal("Ferreteria Central", dto.CustomerName);
        Assert.Equal("Confirmed", dto.Status);
        Assert.Single(dto.Items);
        Assert.Equal("Cemento", dto.Items[0].ProductName);
        Assert.Equal("SKU-001", dto.Items[0].Sku);
    }
}
