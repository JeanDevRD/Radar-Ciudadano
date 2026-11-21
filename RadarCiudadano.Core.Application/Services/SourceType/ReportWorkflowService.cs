using Microsoft.Extensions.Logging;
using RadarCiudadano.Core.Application.DTOs.Report;
using RadarCiudadano.Core.Application.DTOs.User;
using RadarCiudadano.Core.Application.Helpers;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Domain.Common.Enums;
using RadarCiudadano.Core.Domain.Entities;
using RadarCiudadano.Core.Domain.Interfaces;

namespace RadarCiudadano.Core.Application.Services
{
    public class ReportWorkflowService : IReportWorkflowService
    {
        private const int MaxObservationLength = 1000;   // ReportHistory.Observations

        private readonly IReportRepository _reports;
        private readonly IReportHistoryRepository _histories;
        private readonly IInstitutionService _institutions;
        private readonly IAreaService _areas;
        private readonly IAccountServiceForWebApp _accounts;
        private readonly INotificationService _notifications;
        private readonly IAuditLogService _audit;
        private readonly ILogger<ReportWorkflowService> _logger;

        public ReportWorkflowService(
            IReportRepository reports,
            IReportHistoryRepository histories,
            IInstitutionService institutions,
            IAreaService areas,
            IAccountServiceForWebApp accounts,
            INotificationService notifications,
            IAuditLogService audit,
            ILogger<ReportWorkflowService> logger)
        {
            _reports = reports;
            _histories = histories;
            _institutions = institutions;
            _areas = areas;
            _accounts = accounts;
            _notifications = notifications;
            _audit = audit;
            _logger = logger;
        }

        public async Task<ReportWorkflowResult> ChangeStatusAsync(int reportId, ChangeReportStatusDto request, ReportActorDto actor)
        {
            var report = await _reports.GetByIdAsync(reportId);

            // RN-07: un reporte de otra institución se trata como inexistente.
            // GetByIdAsync usa Find, que no aplica el filtro de borrado lógico: se revisa a mano.
            if (report is null || report.IsDeleted || report.InstitutionId != actor.InstitutionId)
            {
                return ReportWorkflowResult.Missing();
            }

            if (!ReportStateMachine.TryParse(request.NewStatus, out var target)
                || !ReportStateMachine.TryParse(report.Status, out var current))
            {
                return ReportWorkflowResult.Fail("El estado indicado no es válido.");
            }

            var observation = string.IsNullOrWhiteSpace(request.Observation) ? null : request.Observation.Trim();
            if (observation?.Length > MaxObservationLength)
            {
                return ReportWorkflowResult.Fail($"La observación no puede pasar de {MaxObservationLength} caracteres.");
            }

            if (!ReportStateMachine.CanTransition(current, target))
            {
                return ReportWorkflowResult.Fail(
                    $"No se puede pasar de \"{ReportLabels.Status(current.ToString())}\" a \"{ReportLabels.Status(target.ToString())}\".");
            }

            if (ReportStateMachine.IsReopen(current, target) && observation is null)
            {
                return ReportWorkflowResult.Fail("Para reabrir un reporte resuelto debes escribir una observación.");
            }

            // RN-02: sin categoría no se puede resolver.
            if (target == ReportStatus.Resolved && report.CategoryId is null)
            {
                return ReportWorkflowResult.Fail("Asigna una categoría al reporte antes de marcarlo como resuelto.");
            }

            if (target == ReportStatus.Assigned && report.AreaId is null && string.IsNullOrEmpty(report.AssignedUserId))
            {
                return ReportWorkflowResult.Fail("Asigna un área o un gestor antes de pasar el reporte a Asignado.");
            }

            // Cerrado exige una respuesta ya enviada al ciudadano.
            if (target == ReportStatus.Closed
                && !_histories.GetAllQueryAsync().Any(h => h!.ReportId == report.Id && h.IsPublicResponse))
            {
                return ReportWorkflowResult.Fail("Para cerrar el reporte debe existir una respuesta enviada al ciudadano.");
            }

            var now = DateTime.UtcNow;
            var previousStatus = report.Status;

            report.Status = target.ToString();
            report.LastModifiedDate = now;

            if (target == ReportStatus.Closed)
            {
                report.ClosedDate = now;
            }

            // RN-05: el cambio y su entrada de historial se guardan en un solo SaveChanges.
            report.ReportHistories.Add(new ReportHistory
            {
                Id = 0,
                ReportId = report.Id,
                UserId = actor.UserId,
                ReportDate = now,
                ActionPerformed = "Cambio de estado",
                PreviousStatus = previousStatus,
                NewStatus = report.Status,
                Observations = observation,
                IpAddress = actor.IpAddress,
                IsPublicResponse = false
            });

            await _reports.UpdateAsync(report, report.Id);

            await NotifyCitizenOfStatusChangeAsync(report, previousStatus);
            await TryAuditAsync("Cambio de estado de reporte", report,
                $"Código: {report.TrackingCode}, {ReportLabels.Status(previousStatus)} → {ReportLabels.Status(report.Status)}", actor);

            return ReportWorkflowResult.Ok();
        }

        public async Task<ReportWorkflowResult> AssignAsync(int reportId, AssignReportDto request, ReportActorDto actor)
        {
            var report = await _reports.GetByIdAsync(reportId);

            if (report is null || report.IsDeleted || report.InstitutionId != actor.InstitutionId)
            {
                return ReportWorkflowResult.Missing();
            }

            if (!ReportStateMachine.CanAssign(report.Status))
            {
                return ReportWorkflowResult.Fail(report.Status == nameof(ReportStatus.PendingClassification)
                    ? "Clasifica el reporte y pásalo a Abierto antes de asignarlo."
                    : "Un reporte resuelto o cerrado ya no se puede asignar.");
            }

            // El área es requerida, activa y de la misma institución (RN-07).
            var area = await _areas.GetDtoById(request.AreaId);
            if (area is null || area.InstitutionId != actor.InstitutionId || !area.IsActive)
            {
                return ReportWorkflowResult.Fail("Selecciona un área activa de tu institución.");
            }

            // El gestor es opcional; si viene, debe ser un usuario activo de la misma institución.
            UserDto? assignee = null;
            if (!string.IsNullOrWhiteSpace(request.AssignedUserId))
            {
                assignee = await _accounts.GetUserById(request.AssignedUserId);
                if (assignee is null || assignee.InstitucionId != actor.InstitutionId || !assignee.Status)
                {
                    return ReportWorkflowResult.Fail("El gestor seleccionado no pertenece a tu institución o está inactivo.");
                }
            }

            // Open / En revisión pasan a Asignado; Asignado / En proceso se reasignan sin cambiar de estado.
            var movesToAssigned = report.Status is nameof(ReportStatus.Open) or nameof(ReportStatus.UnderReview);

            if (report.AreaId == area.Id && report.AssignedUserId == assignee?.Id && !movesToAssigned)
            {
                return ReportWorkflowResult.Fail("El reporte ya tiene esa asignación.");
            }

            string? previousAreaName = null;
            if (report.AreaId is int previousAreaId)
            {
                previousAreaName = (await _areas.GetDtoById(previousAreaId))?.Name;
            }

            var previousUserId = report.AssignedUserId;
            string? previousUserName = null;
            if (!string.IsNullOrEmpty(previousUserId))
            {
                var previousUser = await _accounts.GetUserById(previousUserId);
                previousUserName = previousUser is null ? null : FullName(previousUser);
            }

            var observations =
                $"Área: {previousAreaName ?? "Sin asignar"} → {area.Name}. " +
                $"Gestor: {previousUserName ?? "Sin asignar"} → {(assignee is null ? "Sin asignar" : FullName(assignee))}.";
            if (observations.Length > MaxObservationLength)
            {
                observations = observations[..MaxObservationLength];
            }

            var now = DateTime.UtcNow;
            var previousStatus = report.Status;

            report.AreaId = area.Id;
            report.AssignedUserId = assignee?.Id;
            report.LastModifiedDate = now;

            if (movesToAssigned)
            {
                report.Status = ReportStatus.Assigned.ToString();
            }

            // RN-05: la asignación (y el cambio de estado, si lo hay) quedan en una sola entrada.
            report.ReportHistories.Add(new ReportHistory
            {
                Id = 0,
                ReportId = report.Id,
                UserId = actor.UserId,
                ReportDate = now,
                ActionPerformed = previousAreaName is null && previousUserName is null ? "Asignación" : "Reasignación",
                PreviousStatus = previousStatus,
                NewStatus = report.Status,
                Observations = observations,
                IpAddress = actor.IpAddress,
                IsPublicResponse = false
            });

            await _reports.UpdateAsync(report, report.Id);

            if (movesToAssigned)
            {
                await NotifyCitizenOfStatusChangeAsync(report, previousStatus);
            }

            // Alerta al gestor solo si es uno nuevo, y no a quien acaba de asignárselo a sí mismo.
            if (assignee is not null && assignee.Id != previousUserId && assignee.Id != actor.UserId)
            {
                try
                {
                    await _notifications.SendAssignmentAlertAsync(
                        assignee.Email, FullName(assignee), report.TrackingCode,
                        string.IsNullOrWhiteSpace(report.Subject) ? report.AiSummary : report.Subject,
                        report.Priority, area.Name, request.DetailUrl);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "No se pudo enviar la alerta de asignación del reporte {TrackingCode}.", report.TrackingCode);
                }
            }

            await TryAuditAsync("Asignación de reporte", report,
                $"Código: {report.TrackingCode}, Área: {area.Name}, Gestor: {(assignee is null ? "Sin asignar" : FullName(assignee))}", actor);

            return ReportWorkflowResult.Ok();
        }

        // Nada de lo que sigue debe deshacer un cambio que ya se guardó.
        private async Task NotifyCitizenOfStatusChangeAsync(Report report, string previousStatus)
        {
            // Pendiente -> Abierto se ve igual para el ciudadano ("Recibido"): no se le escribe.
            var visibleChange = CitizenStatus.Label(previousStatus) != CitizenStatus.Label(report.Status);

            if (!visibleChange || string.IsNullOrWhiteSpace(report.ContactEmail))
            {
                return;
            }

            try
            {
                var institution = await _institutions.GetDtoById(report.InstitutionId);
                await _notifications.SendReportStatusChangedAsync(
                    report.ContactEmail, report.TrackingCode, institution?.Name ?? "la institución", report.Status);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "No se pudo notificar el cambio de estado del reporte {TrackingCode}.", report.TrackingCode);
            }
        }

        private async Task TryAuditAsync(string action, Report report, string details, ReportActorDto actor)
        {
            try
            {
                await _audit.LogAsync(action, "Report", report.Id.ToString(), details,
                    userId: actor.UserId, institutionId: actor.InstitutionId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "No se pudo registrar la auditoría ({Action}) del reporte {TrackingCode}.", action, report.TrackingCode);
            }
        }

        private static string FullName(UserDto user) => $"{user.Name} {user.LastName}".Trim();
    }
}