using AutoMapper;
using RadarCiudadano.Core.Application.DTOs.Report;
using RadarCiudadano.Core.Domain.Entities;

namespace RadarCiudadano.Core.Application.Mappings.DTOs.ReportMappers
{
    public class ReportDtoMappingProfile : Profile
    {
        public ReportDtoMappingProfile()
        {
            CreateMap<Report, ReportDto>()
                .ForMember(dest => dest.Incident, opt => opt.MapFrom(src => src.Incident))
                .ReverseMap();
        }
    }
}
