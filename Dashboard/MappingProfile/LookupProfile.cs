using AutoMapper;
using Dashboard.ViewModels;
using DomainLayer.Models.ProductModels;

namespace Dashboard.MappingProfile
{
    public class LookupProfile : Profile
    {
        public LookupProfile()
        {
            CreateMap<ProductBrand, LookupViewModel>().ReverseMap();
            CreateMap<ProductType, LookupViewModel>().ReverseMap();
        }
    }
}