using AutoMapper;
using RadarCiudadano.Core.Application.DTOs.User;
using RadarCiudadano.Core.Application.ViewModels.User;
namespace RadarCiudadano.Core.Application.Mappings.ViewModels.UserMappers
{
    public class RegisterResponseVMMappingProfile : Profile
    {
        public RegisterResponseVMMappingProfile()
        {
            CreateMap<RegisterResponseDto,RegisterResponseViewModel>()
                .ReverseMap();

        }
    }
}
