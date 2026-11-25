using AutoMapper;
using RadarCiudadano.Core.Application.DTOs.AuditLog;
using RadarCiudadano.Core.Application.ViewModels.AuditLog;


namespace RadarCiudadano.Core.Application.ViewModels
{
    public class AuditLogVMMappingProfile : Profile
    {
        public AuditLogVMMappingProfile() 
        {
            CreateMap<AuditLogDto, AuditLogViewModel>()
                .ReverseMap();
        }
    }
}
