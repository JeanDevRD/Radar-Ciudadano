using AutoMapper;
using Microsoft.AspNetCore.Http;
using RadarCiudadano.Core.Application.DTOs.AuditLog;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Domain.Common;
using RadarCiudadano.Core.Domain.Entities;
using RadarCiudadano.Core.Domain.Interfaces;

namespace RadarCiudadano.Core.Application.Services
{
    public class AuditLogService : BaseServices<AuditLog, AuditLogDto>, IAuditLogService
    {
        private readonly IMapper _mapper;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IAccountServiceForWebApp _accountServiceForWebApp;
       
        public AuditLogService(IAuditLogRepository auditLogRepository, IMapper mapper, IHttpContextAccessor httpContextAccessor, IAccountServiceForWebApp accountServiceForWebApp) : base(mapper, auditLogRepository)
        {
            _mapper = mapper;
            _httpContextAccessor = httpContextAccessor;
            _accountServiceForWebApp = accountServiceForWebApp;
        }

        public Task<PageResult<AuditLogDto>> GetPagedAsync(AuditLogFilterDto filter, int page, int pageSize)
        {
            // IQueryable: los filtros se traducen a SQL, no se carga toda la tabla en memoria.
            var query = _repository.GetAllQueryAsync();

            if (filter.InstitutionId.HasValue)
            {
                query = query.Where(a => a!.InstitutionId == filter.InstitutionId.Value);
            }

            if (!string.IsNullOrWhiteSpace(filter.UserId))
            {
                query = query.Where(a => a!.UserId == filter.UserId);
            }

            if (!string.IsNullOrWhiteSpace(filter.Action))
            {
                query = query.Where(a => a!.Action == filter.Action);
            }

            if (filter.FromUtc.HasValue)
            {
                query = query.Where(a => a!.CreatedAt >= filter.FromUtc.Value);
            }

            if (filter.ToUtcExclusive.HasValue)
            {
                query = query.Where(a => a!.CreatedAt < filter.ToUtcExclusive.Value);
            }

            var total = query.Count();

            var items = query
                .OrderByDescending(a => a!.CreatedAt)
                .ThenByDescending(a => a!.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            return Task.FromResult(new PageResult<AuditLogDto>
            {
                Items = _mapper.Map<List<AuditLogDto>>(items),
                TotalCount = total,
                Page = page,
                PageSize = pageSize
            });
        }

        // Tipos de acción que existen en la institución, para el filtro.
        public Task<List<string>> GetActionTypesAsync(int? institutionId)
        {
            var query = _repository.GetAllQueryAsync();

            if (institutionId.HasValue)
            {
                query = query.Where(a => a!.InstitutionId == institutionId.Value);
            }

            var actions = query
                .Select(a => a!.Action)
                .Distinct()
                .OrderBy(a => a)
                .ToList();

            return Task.FromResult(actions);
        }

        public async Task LogAsync(string action, string entityName, string? entityId = null, string? details = null, string? userId = null, int? institutionId = null)
        {
            try
            {
                if (userId is null)
                {
                    var user = await _accountServiceForWebApp.GetCurrentUserAsync();
                    userId = user?.Id;
                    institutionId ??= user?.InstitucionId;
                }

                var auditLog = new AuditLog
                {

                    Id = 0,
                    EntityName = Cut(entityName, 100),
                    InstitutionId = institutionId,
                    UserId = userId,
                    Action = Cut(action, 200),
                    Details = details is null ? null : Cut(details, 250),
                    CreatedAt = DateTime.UtcNow,
                    EntityId = entityId is null ? null : Cut(entityId, 50),
                    IpAddress = _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString()
                };
                await _repository.AddAsync(auditLog);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error logging audit: {ex.Message}", ex);
            }

          

        }

        private static string Cut(string value, int max) => value.Length <= max ? value : value[..max];

    }
}
