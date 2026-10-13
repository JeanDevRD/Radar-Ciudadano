using RadarCiudadano.Core.Application.DTOs.AuditLog;
using RadarCiudadano.Core.Domain.Common;
using RadarCiudadano.Core.Domain.Entities;

namespace RadarCiudadano.Core.Application.Interfaces
{
    public interface IAuditLogService : IBaseServices<AuditLog, AuditLogDto>
    {
        Task<PageResult<AuditLogDto>> GetPagedAsync(AuditLogFilterDto filter, int page, int pageSize);
        Task<List<string>> GetActionTypesAsync(int? institutionId);
        Task LogAsync(string action, string entityName, string? entityId = null, string? details = null, string? userId = null, int? institutionId = null);

    }
}
