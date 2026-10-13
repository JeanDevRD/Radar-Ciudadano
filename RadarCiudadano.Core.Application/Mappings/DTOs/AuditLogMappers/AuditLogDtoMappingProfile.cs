using AutoMapper;
using RadarCiudadano.Core.Application.DTOs.AuditLog;
using RadarCiudadano.Core.Domain.Entities;
namespace RadarCiudadano.Core.Application.Mappings.DTOs.AuditLogMappers
{
    public class AuditLogDtoMappingProfile : Profile
    {
        public AuditLogDtoMappingProfile()
        {
            CreateMap<AuditLog, AuditLogDto>()
                .ReverseMap();
        }
    }
}
