using RadarCiudadano.Core.Application.DTOs.Incident;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Domain.Common;
using RadarCiudadano.Core.Domain.Interfaces;

namespace RadarCiudadano.Core.Application.Services
{
    // Lecturas de incidentes. Mismo patrón que ReportQueryService: los filtros se traducen a SQL.
    public class IncidentQueryService : IIncidentQueryService
    {
        private readonly IIncidentRepository _incidents;
        private readonly IReportRepository _reports;

        public IncidentQueryService(IIncidentRepository incidents, IReportRepository reports)
        {
            _incidents = incidents;
            _reports = reports;
        }

        public Task<PageResult<IncidentListItemDto>> GetPagedAsync(IncidentFilterDto filter, int page, int pageSize)
        {
            var query = _incidents.GetAllQueryAsync()
                .Where(i => i!.InstitutionId == filter.InstitutionId);

            if (!string.IsNullOrWhiteSpace(filter.Status))
            {
                query = query.Where(i => i!.Status == filter.Status);
            }

            if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                var term = filter.SearchTerm.Trim().ToLower();
                query = query.Where(i => i!.Title.ToLower().Contains(term) || i.IncidentCode.ToLower().Contains(term));
            }

            var total = query.Count();
            var totalPages = (int)Math.Ceiling(total / (double)pageSize);
            page = Math.Clamp(page, 1, Math.Max(1, totalPages));

            var items = query
                .OrderByDescending(i => i!.OpeningDate)
                .ThenByDescending(i => i!.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(i => new IncidentListItemDto
                {
                    Id = i!.Id,
                    IncidentCode = i.IncidentCode,
                    Title = i.Title,
                    Status = i.Status,
                    OpeningDate = i.OpeningDate,
                    ClosingDate = i.ClosingDate,
                    ReportCount = i.Reports.Count   // el filtro global excluye los reportes borrados
                })
                .ToList();

            return Task.FromResult(new PageResult<IncidentListItemDto>
            {
                Items = items,
                TotalCount = total,
                Page = page,
                PageSize = pageSize
            });
        }

        public Task<IncidentDetailDto?> GetDetailAsync(int id, int institutionId)
        {
            // RN-07: un incidente de otra institución se trata como inexistente.
            var detail = _incidents.GetAllQueryAsync()
                .Where(i => i!.Id == id && i.InstitutionId == institutionId)
                .Select(i => new IncidentDetailDto
                {
                    Id = i!.Id,
                    IncidentCode = i.IncidentCode,
                    Title = i.Title,
                    Status = i.Status,
                    OpeningDate = i.OpeningDate,
                    ClosingDate = i.ClosingDate
                })
                .FirstOrDefault();

            if (detail is null)
            {
                return Task.FromResult<IncidentDetailDto?>(null);
            }

            detail.Reports = _reports.GetAllQueryAsync()
                .Where(r => r!.IncidentId == id)
                .OrderByDescending(r => r!.RegistrationDate)
                .Select(r => new IncidentReportRowDto
                {
                    Id = r!.Id,
                    TrackingCode = r.TrackingCode,
                    RegistrationDate = r.RegistrationDate,
                    Title = r.Subject ?? r.AiSummary ?? r.OriginalComment.Substring(0, Math.Min(r.OriginalComment.Length, 120)),
                    Status = r.Status,
                    Priority = r.Priority
                })
                .ToList();

            return Task.FromResult<IncidentDetailDto?>(detail);
        }

        public Task<List<IncidentReportRowDto>> GetReportsForSelectionAsync(IEnumerable<int> reportIds, int institutionId)
        {
            var ids = reportIds.Distinct().ToList();
            if (ids.Count == 0)
            {
                return Task.FromResult(new List<IncidentReportRowDto>());
            }

            var rows = _reports.GetAllQueryAsync()
                .Where(r => ids.Contains(r!.Id) && r.InstitutionId == institutionId)
                .OrderByDescending(r => r!.RegistrationDate)
                .Select(r => new IncidentReportRowDto
                {
                    Id = r!.Id,
                    TrackingCode = r.TrackingCode,
                    RegistrationDate = r.RegistrationDate,
                    Title = r.Subject ?? r.AiSummary ?? r.OriginalComment.Substring(0, Math.Min(r.OriginalComment.Length, 120)),
                    Status = r.Status,
                    Priority = r.Priority,
                    IncidentCode = r.Incident != null ? r.Incident.IncidentCode : null
                })
                .ToList();

            return Task.FromResult(rows);
        }
    }
}
