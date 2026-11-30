using AutoMapper;
using Dashboard.ViewModels;
using DomainLayer.Models.ProductModels;

namespace Dashboard.MappingProfile
{
    public class ProductViewModelProfile : Profile
    {
        public ProductViewModelProfile()
        {
            CreateMap<Product, ProductViewModel>()
                .ForMember(d => d.BrandName, o => o.MapFrom(s => s.ProductBrand.Name))
                .ForMember(d => d.TypeName, o => o.MapFrom(s => s.ProductType.Name))
                .ForMember(d => d.Image, o => o.Ignore());

            CreateMap<ProductViewModel, Product>()
                .ForMember(d => d.ProductBrand, o => o.Ignore())
                .ForMember(d => d.ProductType, o => o.Ignore());
        }
    }
}