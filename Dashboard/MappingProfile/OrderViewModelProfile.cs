using AutoMapper;
using Dashboard.ViewModels;
using DomainLayer.Models.OrderModel;
using DomainLayer.Models.OrderModuls;

namespace Dashboard.MappingProfile
{
    public class OrderViewModelProfile : Profile
    {
        public OrderViewModelProfile()
        {
            CreateMap<OrderItem, OrderItemViewModel>()
                .ForMember(d => d.ProductName, o => o.MapFrom(s => s.Product.ProductName))
                .ForMember(d => d.PictureUrl, o => o.MapFrom(s => s.Product.PictureUrl))
                .ForMember(d => d.LineTotal, o => o.MapFrom(s => s.Price * s.Quantity));

            CreateMap<Order, OrderViewModel>()
                .ForMember(d => d.Status, o => o.MapFrom(s => s.OrderStatus))
                .ForMember(d => d.CustomerName, o => o.MapFrom(s => s.Address.FirstName + " " + s.Address.LastName))
                .ForMember(d => d.Street, o => o.MapFrom(s => s.Address.Street))
                .ForMember(d => d.City, o => o.MapFrom(s => s.Address.City))
                .ForMember(d => d.Country, o => o.MapFrom(s => s.Address.Country))
                .ForMember(d => d.DeliveryMethodName, o => o.MapFrom(s => s.DeliveryMethod.ShortName))
                .ForMember(d => d.DeliveryCost, o => o.MapFrom(s => s.DeliveryMethod.Cost))
                .ForMember(d => d.Total, o => o.MapFrom(s => s.SubTotal + s.DeliveryMethod.Cost));
        }
    }
}