using AutoMapper;
using RadarCiudadano.Core.Application.DTOs.ReportHistory;
using RadarCiudadano.Core.Domain.Entities;

namespace RadarCiudadano.Core.Application.Mappings.DTOs.ReportHistoryMappers
{
    public class ReportHistoryDtoMappingProfile : Profile
    {
        public ReportHistoryDtoMappingProfile()
        {
            CreateMap<ReportHistory, ReportHistoryDto>()
                .ReverseMap();
        }
    }
}
