using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RadarCiudadano.Core.Application.DTOs.Incident;
using RadarCiudadano.Core.Application.DTOs.Report;
using RadarCiudadano.Core.Application.Helpers;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Domain.Common.Enums;
using RadarCiudadano.Core.Domain.Entities;
using RadarCiudadano.Core.Domain.Interfaces;

namespace RadarCiudadano.Core.Application.Services
{
    public class IncidentWorkflowService : IIncidentWorkflowService
    {
        private const int MaxTitleLength = 250;
        private const int MaxReportsPerIncident = 200;
        private const int MinMessageLength = 10;
        private const int MaxMessageLength = 2000;   // ReportHistory.Observations

        private readonly IIncidentRepository _incidents;
        private readonly IReportRepository _reports;
        private readonly IInstitutionService _institutions;
        private readonly IAuditLogService _audit;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<IncidentWorkflowService> _logger;

        public IncidentWorkflowService(
            IIncidentRepository incidents,
            IReportRepository reports,
            IInstitutionService institutions,
            IAuditLogService audit,
            IServiceScopeFactory scopeFactory,
            ILogger<IncidentWorkflowService> logger)
        {
            _incidents = incidents;
            _reports = reports;
            _institutions = institutions;
            _audit = audit;
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        // ---------------------------------------------------------------- Crear

        public async Task<IncidentWorkflowResult> CreateAsync(CreateIncidentDto request, ReportActorDto actor)
        {
            var title = request.Title?.Trim();
            if (string.IsNullOrEmpty(title))
            {
                return IncidentWorkflowResult.Fail("Escribe el título del incidente.");
            }
            if (title.Length > MaxTitleLength)
            {
                return IncidentWorkflowResult.Fail($"El título no puede pasar de {MaxTitleLength} caracteres.");
            }

            var ids = request.ReportIds.Distinct().ToList();
            if (ids.Count > MaxReportsPerIncident)
            {
                return IncidentWorkflowResult.Fail($"Un incidente se crea con máximo {MaxReportsPerIncident} reportes; agrega el resto después.");
            }

            var institution = await _institutions.GetDtoById(actor.InstitutionId);
            if (institution is null || !institution.IsActive)
            {
                return IncidentWorkflowResult.Fail("Tu institución no está activa.");
            }

            var reports = new List<Report>();
            foreach (var id in ids)
            {
                var report = await LoadReportAsync(id, actor);
                if (report is null)
                {
                    return IncidentWorkflowResult.Fail("Alguno de los reportes seleccionados no existe.");
                }
                reports.Add(report);
            }

            var now = DateTime.UtcNow;
            var year = DominicanTime.ToLocal(now).Year;
            var sequence = await _incidents.GetLastSequenceAsync(year) + 1;

            var incident = new Incident
            {
                Id = 0,
                IncidentCode = $"INC-{year}-{sequence:D4}",
                InstitutionId = actor.InstitutionId,
                Title = title,
                Status = nameof(IncidentStatus.Open),
                OpeningDate = now
            };

            // RN-06: un reporte solo está en un incidente; al crear desde la selección se mueve (la pantalla ya lo avisó).
            foreach (var report in reports)
            {
                await AttachAsync(incident, report, moveIfLinked: true, actor, now);
            }

            try
            {
                // Un solo SaveChanges: el incidente, los vínculos y los historiales.
                await _incidents.AddAsync(incident);
            }
            catch (Exception ex)
            {
                // Lo más probable: dos incidentes pidieron el mismo código a la vez (índice único).
                _logger.LogError(ex, "No se pudo crear el incidente {Code}.", incident.IncidentCode);
                return IncidentWorkflowResult.Fail("No se pudo crear el incidente. Intenta de nuevo.");
            }

            await TryAuditAsync("Creación de incidente", incident,
                $"Código: {incident.IncidentCode}, Reportes: {reports.Count}", actor);

            return IncidentWorkflowResult.Ok(incident.Id);
        }

        // ------------------------------------------------- Vincular / desvincular

        public async Task<IncidentWorkflowResult> LinkReportAsync(int incidentId, string? trackingCode, bool moveIfLinked, ReportActorDto actor)
        {
            var incident = await _incidents.GetByIdAsync(incidentId);
            if (!InScope(incident, actor))
            {
                return IncidentWorkflowResult.Missing();
            }

            if (!IncidentStateMachine.IsOpen(incident!.Status))
            {
                return IncidentWorkflowResult.Fail("Solo se pueden agregar reportes a un incidente abierto o en seguimiento.");
            }

            var code = trackingCode?.Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(code))
            {
                return IncidentWorkflowResult.Fail("Escribe el código de seguimiento del reporte.");
            }

            var found = await _reports.GetByTrackingCodeAsync(code);   // solo lectura
            var report = found is null ? null : await LoadReportAsync(found.Id, actor);
            if (report is null)
            {
                return IncidentWorkflowResult.Fail("No existe un reporte con ese código en tu institución.");
            }

            var error = await AttachAsync(incident, report, moveIfLinked, actor, DateTime.UtcNow);
            if (error is not null)
            {
                return IncidentWorkflowResult.Fail(error);
            }

            await _incidents.UpdateAsync(incident, incident.Id);

            await TryAuditAsync("Vinculación de reporte a incidente", incident,
                $"Incidente: {incident.IncidentCode}, Reporte: {report.TrackingCode}", actor);

            return IncidentWorkflowResult.Ok(incident.Id);
        }

        public async Task<IncidentWorkflowResult> UnlinkReportAsync(int incidentId, int reportId, ReportActorDto actor)
        {
            var incident = await _incidents.GetByIdAsync(incidentId);
            if (!InScope(incident, actor))
            {
                return IncidentWorkflowResult.Missing();
            }

            if (incident!.Status == nameof(IncidentStatus.Closed))
            {
                return IncidentWorkflowResult.Fail("Un incidente cerrado ya no se puede modificar.");
            }

            var report = await LoadReportAsync(reportId, actor);
            if (report is null || report.IncidentId != incident.Id)
            {
                return IncidentWorkflowResult.Fail("Ese reporte no pertenece al incidente.");
            }

            report.IncidentId = null;
            AddHistory(report, actor, DateTime.UtcNow, "Desvinculado de incidente", $"Incidente: {incident.IncidentCode}.");

            await _reports.UpdateAsync(report, report.Id);

            await TryAuditAsync("Desvinculación de reporte de incidente", incident,
                $"Incidente: {incident.IncidentCode}, Reporte: {report.TrackingCode}", actor);

            return IncidentWorkflowResult.Ok(incident.Id);
        }

        // ------------------------------------------------- Sugerencia de la IA

        public async Task<IncidentWorkflowResult> AcceptSuggestionAsync(int reportId, ReportActorDto actor)
        {
            var report = await LoadReportAsync(reportId, actor);
            if (report is null)
            {
                return IncidentWorkflowResult.Missing();
            }

            if (report.SuggestedIncidentId is not int suggestedId)
            {
                return IncidentWorkflowResult.Fail("El reporte no tiene un incidente sugerido.");
            }

            if (report.IncidentId is not null)
            {
                return IncidentWorkflowResult.Fail("El reporte ya pertenece a un incidente.");
            }

            var incident = await _incidents.GetByIdAsync(suggestedId);
            if (!InScope(incident, actor) || !IncidentStateMachine.IsOpen(incident!.Status))
            {
                return IncidentWorkflowResult.Fail("El incidente sugerido ya no está abierto.");
            }

            var error = await AttachAsync(incident, report, moveIfLinked: false, actor, DateTime.UtcNow);
            if (error is not null)
            {
                return IncidentWorkflowResult.Fail(error);
            }

            await _reports.UpdateAsync(report, report.Id);

            await TryAuditAsync("Sugerencia de incidente aceptada", incident,
                $"Incidente: {incident.IncidentCode}, Reporte: {report.TrackingCode}", actor);

            return IncidentWorkflowResult.Ok(incident.Id);
        }

        public async Task<IncidentWorkflowResult> IgnoreSuggestionAsync(int reportId, ReportActorDto actor)
        {
            var report = await LoadReportAsync(reportId, actor);
            if (report is null)
            {
                return IncidentWorkflowResult.Missing();
            }

            if (report.SuggestedIncidentId is not int suggestedId)
            {
                return IncidentWorkflowResult.Fail("El reporte no tiene un incidente sugerido.");
            }

            var incident = await _incidents.GetByIdAsync(suggestedId);

            report.SuggestedIncidentId = null;
            AddHistory(report, actor, DateTime.UtcNow, "Sugerencia de incidente ignorada",
                incident is null ? null : $"Incidente: {incident.IncidentCode}.");

            await _reports.UpdateAsync(report, report.Id);

            await TryAuditAsync("Sugerencia de incidente ignorada", "Report", report.Id.ToString(),
                $"Reporte: {report.TrackingCode}", actor);

            return IncidentWorkflowResult.Ok();
        }

        // ------------------------------------------------------ Cambio de estado

        public async Task<IncidentWorkflowResult> ChangeStatusAsync(int incidentId, ChangeIncidentStatusDto request, ReportActorDto actor)
        {
            var incident = await _incidents.GetWithReportsAsync(incidentId);
            if (!InScope(incident, actor))
            {
                return IncidentWorkflowResult.Missing();
            }

            if (!IncidentStateMachine.TryParse(request.NewStatus, out var target)
                || !IncidentStateMachine.TryParse(incident!.Status, out var current))
            {
                return IncidentWorkflowResult.Fail("El estado indicado no es válido.");
            }

            if (!IncidentStateMachine.CanTransition(current, target))
            {
                return IncidentWorkflowResult.Fail(
                    $"No se puede pasar de \"{IncidentLabels.Status(current.ToString())}\" a \"{IncidentLabels.Status(target.ToString())}\".");
            }

            var message = request.Message?.Trim();
            var recipients = new List<(string Email, string Code)>();
            var affectedCount = 0;

            if (target == IncidentStatus.Resolved)
            {
                if (string.IsNullOrEmpty(message) || message.Length < MinMessageLength)
                {
                    return IncidentWorkflowResult.Fail($"Escribe el mensaje de resolución (mínimo {MinMessageLength} caracteres).");
                }
                if (message.Length > MaxMessageLength)
                {
                    return IncidentWorkflowResult.Fail($"El mensaje no puede pasar de {MaxMessageLength} caracteres.");
                }

                var affected = incident.Reports
                    .Where(r => r.Status != nameof(ReportStatus.Closed))
                    .ToList();

                // RN-02: sin categoría un reporte no puede resolverse. Se avisa antes de tocar nada.
                var withoutCategory = affected.Where(r => r.CategoryId is null).Select(r => r.TrackingCode).ToList();
                if (withoutCategory.Count > 0)
                {
                    var sample = string.Join(", ", withoutCategory.Take(5)) + (withoutCategory.Count > 5 ? "…" : "");
                    return IncidentWorkflowResult.Fail(
                        $"Hay {withoutCategory.Count} reporte(s) sin categoría ({sample}). Clasifícalos antes de resolver el incidente.");
                }

                var now = DateTime.UtcNow;

                foreach (var report in affected)
                {
                    var previous = report.Status;

                    report.Status = nameof(ReportStatus.Resolved);
                    report.LastModifiedDate = now;
                    report.FirstResponseDate ??= now;

                    // El mensaje queda como respuesta pública: el ciudadano lo ve al consultar su código.
                    report.ReportHistories.Add(new ReportHistory
                    {
                        Id = 0,
                        ReportId = report.Id,
                        UserId = actor.UserId,
                        ReportDate = now,
                        ActionPerformed = $"Incidente {incident.IncidentCode} resuelto",
                        PreviousStatus = previous,
                        NewStatus = report.Status,
                        Observations = message,
                        IpAddress = actor.IpAddress,
                        IsPublicResponse = true
                    });

                    if (!string.IsNullOrWhiteSpace(report.ContactEmail))
                    {
                        recipients.Add((report.ContactEmail, report.TrackingCode));
                    }
                }

                affectedCount = affected.Count;
            }

            var previousStatus = incident.Status;
            incident.Status = target.ToString();

            if (target == IncidentStatus.Closed)
            {
                incident.ClosingDate = DateTime.UtcNow;
            }

            try
            {
                // Una sola transacción: estado del incidente + estado e historial de cada reporte.
                await _incidents.UpdateAsync(incident, incident.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "No se pudo cambiar el estado del incidente {Code}.", incident.IncidentCode);
                return IncidentWorkflowResult.Fail("No se pudo guardar el cambio. No se modificó ningún reporte.");
            }

            if (recipients.Count > 0)
            {
                var institution = await _institutions.GetDtoById(incident.InstitutionId);
                QueueEmails(recipients, institution?.Name ?? "la institución", message!);
            }

            await TryAuditAsync("Cambio de estado de incidente", incident,
                $"Código: {incident.IncidentCode}, {IncidentLabels.Status(previousStatus)} → {IncidentLabels.Status(incident.Status)}, Reportes afectados: {affectedCount}", actor);

            return IncidentWorkflowResult.Ok(incident.Id);
        }

        // ------------------------------------------------------------- Privados

        private static bool InScope(Incident? incident, ReportActorDto actor) =>
            incident is not null && incident.InstitutionId == actor.InstitutionId;

        // Un reporte de otra institución o borrado se trata como inexistente (RN-07).
        // GetByIdAsync usa Find, que no aplica el filtro de borrado lógico: se revisa a mano.
        private async Task<Report?> LoadReportAsync(int id, ReportActorDto actor)
        {
            var report = await _reports.GetByIdAsync(id);
            return report is null || report.IsDeleted || report.InstitutionId != actor.InstitutionId ? null : report;
        }

        // Asocia el reporte al incidente (sin guardar). Devuelve un mensaje de error o null.
        private async Task<string?> AttachAsync(Incident incident, Report report, bool moveIfLinked, ReportActorDto actor, DateTime now)
        {
            if (report.IncidentId is int currentId && currentId == incident.Id && incident.Id != 0)
            {
                return $"El reporte {report.TrackingCode} ya pertenece a este incidente.";
            }

            string? previousCode = null;
            if (report.IncidentId is int previousId)
            {
                previousCode = (await _incidents.GetByIdAsync(previousId))?.IncidentCode ?? "otro incidente";

                if (!moveIfLinked)
                {
                    return $"El reporte {report.TrackingCode} ya pertenece al incidente {previousCode}. Marca la casilla para moverlo.";
                }
            }

            report.Incident = incident;   // EF resuelve la clave, incluso si el incidente aún no se guardó

            if (report.SuggestedIncidentId == incident.Id && incident.Id != 0)
            {
                report.SuggestedIncidentId = null;
            }

            AddHistory(report, actor, now,
                previousCode is null ? "Vinculado a incidente" : "Movido de incidente",
                previousCode is null
                    ? $"Incidente: {incident.IncidentCode}."
                    : $"Incidente: {previousCode} → {incident.IncidentCode}.");

            return null;
        }

        // RN-05: toda acción sobre el reporte deja una entrada inmutable en el historial.
        private static void AddHistory(Report report, ReportActorDto actor, DateTime now, string action, string? observations)
        {
            report.LastModifiedDate = now;
            report.ReportHistories.Add(new ReportHistory
            {
                Id = 0,
                ReportId = report.Id,
                UserId = actor.UserId,
                ReportDate = now,
                ActionPerformed = action,
                PreviousStatus = report.Status,
                NewStatus = report.Status,
                Observations = observations,
                IpAddress = actor.IpAddress,
                IsPublicResponse = false
            });
        }

        // Los correos salen después de guardar y en segundo plano: resolver un incidente con 60 reportes
        // no debe dejar la pantalla esperando 60 envíos SMTP, y un fallo de correo no deshace nada.
        private void QueueEmails(List<(string Email, string Code)> recipients, string institutionName, string message)
        {
            _ = Task.Run(async () =>
            {
                using var scope = _scopeFactory.CreateScope();
                var notifications = scope.ServiceProvider.GetRequiredService<INotificationService>();

                foreach (var (email, code) in recipients)
                {
                    try
                    {
                        await notifications.SendReportResponseAsync(email, code, institutionName, message);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "No se pudo enviar la resolución del incidente al reporte {TrackingCode}.", code);
                    }
                }
            });
        }

        private Task TryAuditAsync(string action, Incident incident, string details, ReportActorDto actor) =>
            TryAuditAsync(action, "Incident", incident.Id.ToString(), details, actor);

        private async Task TryAuditAsync(string action, string entityName, string entityId, string details, ReportActorDto actor)
        {
            try
            {
                await _audit.LogAsync(action, entityName, entityId, details,
                    userId: actor.UserId, institutionId: actor.InstitutionId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "No se pudo registrar la auditoría ({Action}).", action);
            }
        }
    }
}
