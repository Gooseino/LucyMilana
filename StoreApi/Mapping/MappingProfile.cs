using AutoMapper;
using StoreApi.DTOs;
using StoreApi.Models;

namespace StoreApi.Mapping;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        CreateMap<User, UserDto>().ForMember(d => d.Role, o => o.MapFrom(s => s.Role.Name));
        CreateMap<Category, CategoryDto>();
        CreateMap<Product, ProductDto>().ForMember(d => d.CategoryName, o => o.MapFrom(s => s.Category.Name));
        CreateMap<ProductEditDto, Product>();
        CreateMap<OrderItem, OrderItemDto>().ForMember(d => d.ProductName, o => o.MapFrom(s => s.Product.Name));
        CreateMap<Order, OrderDto>().ForMember(d => d.StatusName, o => o.MapFrom(s => s.Status.Name));
        CreateMap<UpdateOrderDto, Order>();
    }
}
