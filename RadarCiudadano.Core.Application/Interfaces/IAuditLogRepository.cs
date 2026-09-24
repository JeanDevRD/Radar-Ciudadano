using RadarCiudadano.Core.Application.DTOs.AuditLog;
using RadarCiudadano.Core.Domain.Entities;

namespace RadarCiudadano.Core.Application.Interfaces
{
    public interface IAuditLogService : IBaseServices<AuditLog,AuditLogDto>
    {
    }
}
