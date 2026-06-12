using AutoMapper;
using Firmeza.Api.Controllers;
using Firmeza.Api.Infrastructure;
using Firmeza.Api.Contracts.Products;
using Firmeza.Data;
using Firmeza.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Firmeza.Tests;

public class ProductsControllerTests
{
    [Fact]
    public async Task GetById_ReturnsProductDto()
    {
        await using var context = CreateContext();
        context.Products.Add(new Product
        {
            Sku = "SKU-001",
            Name = "Cemento",
            UnitPrice = 25m,
            Stock = 10m,
            IsActive = true
        });
        await context.SaveChangesAsync();

        var controller = new ProductsController(context, CreateMapper());

        var result = await controller.GetById(1);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var dto = Assert.IsType<ProductDto>(ok.Value);
        Assert.Equal("SKU-001", dto.Sku);
        Assert.Equal("Cemento", dto.Name);
    }

    [Fact]
    public async Task Create_ReturnsConflict_WhenSkuAlreadyExists()
    {
        await using var context = CreateContext();
        context.Products.Add(new Product
        {
            Sku = "SKU-001",
            Name = "Cemento",
            UnitPrice = 25m,
            Stock = 10m,
            IsActive = true
        });
        await context.SaveChangesAsync();

        var controller = new ProductsController(context, CreateMapper());

        var result = await controller.Create(new ProductCreateDto
        {
            Sku = "SKU-001",
            Name = "Arena",
            UnitPrice = 15m,
            Stock = 5m
        });

        var conflict = Assert.IsType<ConflictObjectResult>(result.Result);
        Assert.NotNull(conflict.Value);
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        return new ApplicationDbContext(options);
    }

    private static IMapper CreateMapper()
    {
        var configuration = new MapperConfiguration(cfg => cfg.AddProfile<ApiMappingProfile>());
        return configuration.CreateMapper();
    }
}
