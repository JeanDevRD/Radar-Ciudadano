using RadarCiudadano.Core.Application.DTOs.Report;
using RadarCiudadano.Core.Application.Helpers;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Domain.Common;
using RadarCiudadano.Core.Domain.Common.Enums;
using RadarCiudadano.Core.Domain.Interfaces;

namespace RadarCiudadano.Core.Application.Services
{
    public class ReportQueryService : IReportQueryService
    {
        private readonly IReportRepository _reports;
        private readonly IAccountServiceForWebApp _accounts;
        private readonly IIncidentService _incidents;

        public ReportQueryService(IReportRepository reports, IAccountServiceForWebApp accounts, IIncidentService incidents)
        {
            _reports = reports;
            _accounts = accounts;
            _incidents = incidents;
        }

        public async Task<ReportDetailDto?> GetDetailAsync(int id, int institutionId)
        {
            var report = await _reports.GetDetailAsync(id);

            // RN-07: un reporte de otra institución se trata como inexistente.
            if (report is null || report.InstitutionId != institutionId)
            {
                return null;
            }

            var names = new Dictionary<string, string>();

            async Task<string> NameOfAsync(string userId)
            {
                if (names.TryGetValue(userId, out var cached))
                {
                    return cached;
                }

                var user = await _accounts.GetUserById(userId);
                var name = user is null ? "Usuario no disponible" : $"{user.Name} {user.LastName}".Trim();
                names[userId] = name;
                return name;
            }

            var history = new List<ReportHistoryRowDto>();
            foreach (var h in report.ReportHistories.OrderByDescending(h => h.ReportDate).ThenByDescending(h => h.Id))
            {
                history.Add(new ReportHistoryRowDto
                {
                    Date = h.ReportDate,
                    UserName = string.IsNullOrEmpty(h.UserId) ? "Sistema" : await NameOfAsync(h.UserId),
                    Action = h.ActionPerformed,
                    PreviousStatus = h.PreviousStatus,
                    NewStatus = h.NewStatus,
                    Observations = h.Observations,
                    IsPublicResponse = h.IsPublicResponse
                });
            }

            var assignedName = string.IsNullOrEmpty(report.AssignedUserId) ? null : await NameOfAsync(report.AssignedUserId);

            var linked = report.IncidentId is int linkedId ? await _incidents.GetDtoById(linkedId) : null;
            var suggested = report.SuggestedIncidentId is int suggestedId && suggestedId != report.IncidentId
                ? await _incidents.GetDtoById(suggestedId)
                : null;

            return new ReportDetailDto
            {
                Id = report.Id,
                TrackingCode = report.TrackingCode,
                RegistrationDate = report.RegistrationDate,
                LastModifiedDate = report.LastModifiedDate,
                FirstResponseDate = report.FirstResponseDate,
                ClosedDate = report.ClosedDate,
                InstitutionName = report.Institution?.Name ?? "—",
                SourceChannel = report.SourceChannel,
                SourceUrl = report.SourceUrl,
                Subject = report.Subject,
                OriginalComment = report.OriginalComment,
                Status = report.Status,
                IsAnonymous = report.IsAnonymous,
                ContactEmail = report.IsAnonymous ? null : report.ContactEmail,
                HasContactEmail = !string.IsNullOrWhiteSpace(report.ContactEmail),
                AreaId = report.AreaId,
                AreaName = report.Area?.Name,
                CategoryId = report.CategoryId,
                CategoryName = report.Category?.Name,
                Priority = report.Priority,
                Sentiment = report.Sentiment,
                AiSummary = report.AiSummary,
                Keywords = report.Keywords,
                AssignedUserId = report.AssignedUserId,
                AssignedUserName = assignedName,
                IncidentId = report.IncidentId,
                IncidentCode = linked?.IncidentCode,
                IncidentTitle = linked?.Title,
                SuggestedIncidentId = suggested?.Id,
                SuggestedIncidentCode = suggested?.IncidentCode,
                SuggestedIncidentTitle = suggested?.Title,
                HasAttachment = !string.IsNullOrEmpty(report.AttachmentStoredFileName),
                AttachmentFileName = report.AttachmentFileName,
                AttachmentSizeBytes = report.AttachmentSizeBytes,
                History = history
            };
        }

        public Task<ReportAttachmentDto?> GetAttachmentAsync(int reportId, int institutionId)
        {
            var attachment = _reports.GetAllQueryAsync()
                .Where(r => r!.Id == reportId && r.InstitutionId == institutionId && r.AttachmentStoredFileName != null)
                .Select(r => new ReportAttachmentDto
                {
                    StoredFileName = r!.AttachmentStoredFileName!,
                    FileName = r.AttachmentFileName ?? r.AttachmentStoredFileName!
                })
                .FirstOrDefault();

            return Task.FromResult(attachment);
        }

        // Mismo patrón que AuditLogService: los filtros se traducen a SQL.
        // El filtro global del contexto ya excluye los reportes borrados lógicamente.
        public Task<PageResult<ReportListItemDto>> GetPagedAsync(ReportFilterDto filter, int page, int pageSize)
        {
            var query = _reports.GetAllQueryAsync()
                .Where(r => r!.InstitutionId == filter.InstitutionId);

            if (filter.AreaId.HasValue)
            {
                query = query.Where(r => r!.AreaId == filter.AreaId.Value);
            }

            if (filter.CategoryId.HasValue)
            {
                query = query.Where(r => r!.CategoryId == filter.CategoryId.Value);
            }

            if (!string.IsNullOrWhiteSpace(filter.Priority))
            {
                query = query.Where(r => r!.Priority == filter.Priority);
            }

            if (!string.IsNullOrWhiteSpace(filter.Sentiment))
            {
                if (filter.Sentiment == ReportLabels.NegativeSentimentFilter)
                {
                    query = query.Where(r => r!.Sentiment == nameof(Sentiment.Negative) || r.Sentiment == nameof(Sentiment.VeryNegative));
                }
                else
                {
                    query = query.Where(r => r!.Sentiment == filter.Sentiment);
                }
            }

            if (!string.IsNullOrWhiteSpace(filter.Status))
            {
                query = query.Where(r => r!.Status == filter.Status);
            }

            if (!string.IsNullOrWhiteSpace(filter.SourceChannel))
            {
                query = query.Where(r => r!.SourceChannel == filter.SourceChannel);
            }

            if (filter.FromUtc.HasValue)
            {
                query = query.Where(r => r!.RegistrationDate >= filter.FromUtc.Value);
            }

            if (filter.ToUtcExclusive.HasValue)
            {
                query = query.Where(r => r!.RegistrationDate < filter.ToUtcExclusive.Value);
            }

            if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                var term = filter.SearchTerm.Trim().ToLower();

                // Asunto, comentario, resumen de la IA y palabras clave (más el código, útil para el gestor).
                query = query.Where(r =>
                    r!.TrackingCode.ToLower().Contains(term)
                    || (r.Subject != null && r.Subject.ToLower().Contains(term))
                    || r.OriginalComment.ToLower().Contains(term)
                    || (r.AiSummary != null && r.AiSummary.ToLower().Contains(term))
                    || (r.Keywords != null && r.Keywords.ToLower().Contains(term)));
            }

            var total = query.Count();
            var totalPages = (int)Math.Ceiling(total / (double)pageSize);
            page = Math.Clamp(page, 1, Math.Max(1, totalPages));

            var items = query
                .OrderByDescending(r => r!.RegistrationDate)
                .ThenByDescending(r => r!.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(r => new ReportListItemDto
                {
                    Id = r!.Id,
                    TrackingCode = r.TrackingCode,
                    RegistrationDate = r.RegistrationDate,
                    Subject = r.Subject,
                    AiSummary = r.AiSummary,
                    CommentPreview = r.OriginalComment.Substring(0, Math.Min(r.OriginalComment.Length, 120)),
                    CategoryName = r.Category != null ? r.Category.Name : null,
                    AreaName = r.Area != null ? r.Area.Name : null,
                    Priority = r.Priority,
                    Sentiment = r.Sentiment,
                    Status = r.Status,
                    SourceChannel = r.SourceChannel,
                    HasAttachment = r.AttachmentStoredFileName != null
                })
                .ToList();

            return Task.FromResult(new PageResult<ReportListItemDto>
            {
                Items = items,
                TotalCount = total,
                Page = page,
                PageSize = pageSize
            });
        }
    }
}
