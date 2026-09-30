using AutoMapper;
using RadarCiudadano.Core.Application.DTOs.User;
using RadarCiudadano.Core.Application.ViewModels.User;
namespace RadarCiudadano.Core.Application.Mappings.ViewModels.UserMappers
{
    public class SaveUserVMMappingProfile : Profile
    {
        public SaveUserVMMappingProfile()
        {
            CreateMap<SaveUserDto, SaveUserViewModel>()
                .ForMember(dest => dest.PhotoFile, opt => opt.Ignore())
                .ReverseMap();
        }
    }
}
