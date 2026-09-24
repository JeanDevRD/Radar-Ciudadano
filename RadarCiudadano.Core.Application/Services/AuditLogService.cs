using AutoMapper;
using RadarCiudadano.Core.Application.DTOs.AuditLog;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Domain.Entities;
using RadarCiudadano.Core.Domain.Interfaces;

namespace RadarCiudadano.Core.Application.Services
{
    public class AuditLogService : BaseServices<AuditLog, AuditLogDto>, IAuditLogService
    {
        public AuditLogService(IAuditLogRepository auditLogRepository, IMapper mapper) : base(mapper, auditLogRepository)
        {
        }

    }
}
