using AutoMapper;
using Challenges.Models;
using Challenges.DTOs;

namespace Challenges.Helpers
{
    public class AutoMapperProfile : Profile
    {
        public AutoMapperProfile()
        {
            CreateMap<User, UserDTO>().ReverseMap();
            CreateMap<CreateUserDTO, User>()
                .ForMember(dest => dest.UserId, opt => opt.Ignore());
            CreateMap<Product, ProductDTO>().ReverseMap();
            CreateMap<CreateProductDTO, Product>()
                .ForMember(dest => dest.ProductId, opt => opt.Ignore());
        }
    }
}
