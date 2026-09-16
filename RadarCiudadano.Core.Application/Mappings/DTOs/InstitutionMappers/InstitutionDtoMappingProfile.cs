using AutoMapper;
using RadarCiudadano.Core.Application.DTOs.Institution;
using RadarCiudadano.Core.Domain.Entities;

namespace RadarCiudadano.Core.Application.Mappings.DTOs.InstitutionMappers
{
    public class InstitutionDtoMappingProfile : Profile
    {
        public InstitutionDtoMappingProfile()
        {
            CreateMap<Institution, InstitutionDto>()
                .ForMember(dest => dest.Reports, opt => opt.MapFrom(src => src.Reports))
                .ReverseMap();
        }
    }
}
