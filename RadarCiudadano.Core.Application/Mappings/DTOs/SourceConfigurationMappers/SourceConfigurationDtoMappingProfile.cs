
using AutoMapper;
using RadarCiudadano.Core.Application.DTOs.SourceConfiguration;
using RadarCiudadano.Core.Domain.Entities;

namespace RadarCiudadano.Core.Application.Mappings.DTOs.SourceConfigurationMappers
{
    public class SourceConfigurationDtoMappingProfile : Profile
    {
        public SourceConfigurationDtoMappingProfile()
        {
            CreateMap<SourceConfiguration, SourceConfigurationDto>()
                .ReverseMap();
        }
    }
}
