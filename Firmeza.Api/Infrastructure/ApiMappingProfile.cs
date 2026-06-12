using AutoMapper;
using Firmeza.Api.Contracts.Auth;
using Firmeza.Api.Contracts.Customers;
using Firmeza.Api.Contracts.Products;
using Firmeza.Api.Contracts.Sales;
using Firmeza.Models;

namespace Firmeza.Api.Infrastructure;

public class ApiMappingProfile : Profile
{
    public ApiMappingProfile()
    {
        CreateMap<Product, ProductDto>().ReverseMap();
        CreateMap<ProductCreateDto, Product>();
        CreateMap<ProductUpdateDto, Product>();

        CreateMap<Customer, CustomerDto>().ReverseMap();
        CreateMap<CustomerCreateDto, Customer>();
        CreateMap<CustomerUpdateDto, Customer>();

        CreateMap<SaleItem, SaleItemDto>()
            .ForMember(dest => dest.ProductName, opt => opt.MapFrom(src => src.Product.Name))
            .ForMember(dest => dest.Sku, opt => opt.MapFrom(src => src.Product.Sku));

        CreateMap<Sale, SaleDto>()
            .ForMember(dest => dest.CustomerName, opt => opt.MapFrom(src => src.Customer.BusinessName))
            .ForMember(dest => dest.Status, opt => opt.MapFrom(src => src.Status.ToString()))
            .ForMember(dest => dest.ReceiptFileName, opt => opt.MapFrom(src => src.ReceiptFileName))
            .ForMember(dest => dest.Items, opt => opt.MapFrom(src => src.Items));
    }
}
