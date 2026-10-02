using AutoMapper;
using RadarCiudadano.Core.Application.DTOs.Institution;
using RadarCiudadano.Core.Application.ViewModels.Institution;
namespace RadarCiudadano.Core.Application.Mappings.ViewModels.InstitutionMappers
{
    public class InstitutionVMMappingProfile : Profile
    {
        public InstitutionVMMappingProfile()
        {
            CreateMap<InstitutionDto, InstitutionViewModel>()
                .ForMember(dest => dest.LogoFile, opt => opt.Ignore())
                .ReverseMap();
        }
    }
}
