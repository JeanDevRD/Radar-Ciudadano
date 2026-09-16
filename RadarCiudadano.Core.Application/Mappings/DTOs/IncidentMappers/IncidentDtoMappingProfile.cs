using AutoMapper;
using RadarCiudadano.Core.Application.DTOs.Incident;
using RadarCiudadano.Core.Domain.Entities;

namespace RadarCiudadano.Core.Application.Mappings.DTOs.IncidentMappers
{
    public class IncidentDtoMappingProfile : Profile
    {
        public IncidentDtoMappingProfile()
        {
            CreateMap<Incident, IncidentDto>()
                .ForMember(dest => dest.Reports, opt => opt.MapFrom(src => src.Reports))
                .ReverseMap();
        }
    }
}
