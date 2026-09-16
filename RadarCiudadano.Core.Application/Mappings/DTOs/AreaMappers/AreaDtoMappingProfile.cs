using AutoMapper;
using RadarCiudadano.Core.Application.DTOs.Area;
using RadarCiudadano.Core.Domain.Entities;

namespace RadarCiudadano.Core.Application.Mappings.DTOs.AreaMappers
{
    public class AreaDtoMappingProfile : Profile
    {
        public AreaDtoMappingProfile() 
        {
            CreateMap<Area, AreaDto>()
                .ForMember(dest => dest.Reports, opt => opt.MapFrom(src => src.Reports))
                .ReverseMap();
        }
    }
}
