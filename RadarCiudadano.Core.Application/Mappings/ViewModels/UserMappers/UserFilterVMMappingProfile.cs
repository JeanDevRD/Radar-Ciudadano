using AutoMapper;
using RadarCiudadano.Core.Application.DTOs.User;
using RadarCiudadano.Core.Application.ViewModels.User;
namespace RadarCiudadano.Core.Application.Mappings.ViewModels.UserMappers
{
    class UserFilterVMMappingProfile : Profile
    {
        public UserFilterVMMappingProfile()
        {
            CreateMap<UserFilterDto, UserFilterViewModel>()
                .ReverseMap();
        }
    }
}
