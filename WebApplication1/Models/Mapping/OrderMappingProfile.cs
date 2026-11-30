using AutoMapper;
using WebApplication1.Models.DTO;

namespace WebApplication1.Models.Mapping;

public class OrderMappingProfile : Profile
{
    public OrderMappingProfile()
    {
        CreateMap<OrderItem, OrderItemDto>()
            .ForMember(dest => dest.TotalPrice, opt => opt.MapFrom(src => src.Quantity * src.UnitPrice))
            .ForMember(dest => dest.ProductName, opt => opt.MapFrom(src => src.Product.Name));
        CreateMap<Order, OrderDto>()
            .ForMember(d => d.OrderItems, opt => opt.MapFrom(src => src.OrderItems))
            .ForMember(d => d.Price, opt => opt.MapFrom(src => src.OrderItems.Sum(i => i.UnitPrice * i.Quantity)));
    }
    
}