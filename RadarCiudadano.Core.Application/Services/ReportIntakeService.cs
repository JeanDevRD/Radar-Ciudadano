using Microsoft.Extensions.Logging;
using RadarCiudadano.Core.Application.DTOs.Ai;
using RadarCiudadano.Core.Application.DTOs.Report;
using RadarCiudadano.Core.Application.DTOs.ReportHistory;
using RadarCiudadano.Core.Application.DTOs.SourceConfiguration;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Domain.Common.Enums;
using RadarCiudadano.Core.Domain.Interfaces;
using System.ComponentModel.DataAnnotations;

namespace RadarCiudadano.Core.Application.Services
{
    public class ReportIntakeService : IReportIntakeService
    {
        private const int MaxCommentLength = 4000;
        private const int MaxSubjectLength = 250;
        private const int MaxEmailLength = 200;
        private const int MaxExternalIdLength = 200;
        private const int MaxSourceUrlLength = 500;

        private readonly IReportService _reports;
        private readonly IReportRepository _reportRepository;
        private readonly IInstitutionService _institutions;
        private readonly ICategoryService _categories;
        private readonly IAreaService _areas;
        private readonly IIncidentQuery _incidentQuery;
        private readonly IAiClassifier _classifier;
        private readonly ITrackingCodeGenerator _codeGenerator;
        private readonly INotificationService _notifications;
        private readonly IAuditLogService _audit;
        private readonly ILogger<ReportIntakeService> _logger;
        private readonly IAiClassificationContextFactory _contextFactory;

        public ReportIntakeService(
            IReportService reports,
            IReportRepository reportRepository,
            IInstitutionService institutions,
            ICategoryService categories,
            IAreaService areas,
            IIncidentQuery incidentQuery,
            IAiClassifier classifier,
            ITrackingCodeGenerator codeGenerator,
            INotificationService notifications,
            IAuditLogService audit,
            IAiClassificationContextFactory contextFactory,
            ILogger<ReportIntakeService> logger)
        {
            _reports = reports;
            _reportRepository = reportRepository;
            _institutions = institutions;
            _categories = categories;
            _areas = areas;
            _incidentQuery = incidentQuery;
            _classifier = classifier;
            _codeGenerator = codeGenerator;
            _notifications = notifications;
            _audit = audit;
            _logger = logger;
            _contextFactory = contextFactory;
        }

        public async Task<ReportIntakeResultDto> CreateAsync(ReportIntakeRequestDto request, CancellationToken cancellationToken = default)
        {
            // 1. Validación de formato y campos obligatorios.
            var errors = Validate(request, out var channel);

            // RN-01: la institución debe existir y estar activa.
            var institution = await _institutions.GetDtoById(request.InstitutionId);
            if (institution is null || !institution.IsActive)
            {
                errors.Add(new FieldErrorDto("InstitutionId", "Selecciona una institución activa."));
            }

            if (errors.Count > 0 || institution is null)
            {
                return ReportIntakeResultDto.Invalid(errors);
            }

            var subject = NullIfBlank(request.Subject);
            var comment = request.Comment.Trim();
            var externalId = NullIfBlank(request.ExternalId);
            var contactEmail = NullIfBlank(request.ContactEmail);

            // 2. Deduplicación por ExternalId dentro de la institución.
            if (externalId is not null && await _reportRepository.ExistsByExternalIdAsync(institution.Id, externalId))
            {
                return ReportIntakeResultDto.Duplicate();
            }

            // 3. Clasificación con IA. Si falla, el reporte se guarda igual como PendingClassification.
            var aiRequest = await _contextFactory.BuildAsync(institution.Id, subject, comment);
            var ai = await _classifier.ClassifyAsync(aiRequest, cancellationToken);

            var status = ai.Success ? ReportStatus.Open : ReportStatus.PendingClassification;
            var now = DateTime.UtcNow;
            var code = await _codeGenerator.GenerateAsync();

            // 4. Ensamblado: el reporte y su primera entrada de historial (RN-05) se guardan en un solo SaveChanges.
            var dto = new ReportDto
            {
                Id = 0,
                TrackingCode = code,
                InstitutionId = institution.Id,
                CategoryId = ai.CategoryId,
                AreaId = ai.AreaId,
                IncidentId = null,   // la IA solo sugiere; vincular es decisión del gestor (RN-06)
                ExternalId = externalId,
                Subject = subject,
                SourceChannel = channel.ToString(),
                OriginalComment = comment,
                Sentiment = ai.Sentiment?.ToString(),
                Priority = ai.Priority?.ToString(),
                AiSummary = ai.Summary,
                Keywords = ai.Keywords,
                Status = status.ToString(),
                IsAnonymous = request.IsAnonymous,
                ContactEmail = contactEmail,
                SourceUrl = NullIfBlank(request.SourceUrl),
                RegistrationDate = now,
                ReportHistories =
                [
                    new ReportHistoryDto
                    {
                        Id = 0,
                        ReportId = 0,
                        UserId = null,   // el ciudadano nunca inicia sesión
                        ReportDate = now,
                        ActionPerformed = "Reporte recibido",
                        PreviousStatus = null,
                        NewStatus = status.ToString(),
                        Observations = BuildHistoryNote(channel, ai, aiRequest),
                        IpAddress = null,
                        IsPublicResponse = false
                    }
                ]
            };

            var saved = await _reports.SaveDtoAsync(dto)
                ?? throw new InvalidOperationException("No se pudo guardar el reporte.");

            // 5. Post-procesamiento: nada de esto debe tumbar un reporte que ya se guardó.
            if (contactEmail is not null)
            {
                try
                {
                    await _notifications.SendReportReceivedAsync(contactEmail, saved.TrackingCode, institution.Name);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "No se pudo enviar la notificación del reporte {TrackingCode}.", saved.TrackingCode);
                }
            }

            try
            {
                await _audit.LogAsync("Creación de reporte", "Report", saved.Id.ToString(),
                    $"Código: {saved.TrackingCode}, Canal: {channel}", institutionId: institution.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "No se pudo registrar la auditoría del reporte {TrackingCode}.", saved.TrackingCode);
            }

            return ReportIntakeResultDto.Created(saved.TrackingCode, ai.Success);
        }

        private async Task<AiClassificationRequest> BuildAiRequestAsync(int institutionId, string? subject, string comment)
        {
            // RN-09: la IA solo ve las categorías y áreas activas de esta institución.
            var categories = (await _categories.GetAllByInstitution(institutionId))
                .Where(c => c.IsActive)
                .Select(c => new AiCategoryOption(c.Id, c.Name, c.Description))
                .ToList();

            var areas = (await _areas.GetAllByInstitution(institutionId))
                .Where(a => a.IsActive)
                .Select(a => new AiAreaOption(a.Id, a.Name))
                .ToList();

            // El contexto de incidentes es opcional: si la consulta falla, se clasifica sin él.
            var incidents = new List<AiIncidentOption>();
            try
            {
                incidents = (await _incidentQuery.GetOpenByInstitutionAsync(institutionId))
                    .Select(i => new AiIncidentOption(i.Id, i.IncidentCode, i.Title))
                    .ToList();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "No se pudieron cargar los incidentes abiertos de la institución {InstitutionId}.", institutionId);
            }

            return new AiClassificationRequest(subject, comment, categories, areas, incidents);
        }

        private static string BuildHistoryNote(SourceTypes channel, AiClassificationResult ai, AiClassificationRequest aiRequest)
        {
            var parts = new List<string> { $"Canal: {channel}." };

            if (!ai.Success)
            {
                parts.Add("Pendiente de clasificación: la IA no estuvo disponible.");
            }
            else
            {
                if (ai.CategoryId is null)
                {
                    parts.Add("La IA no asignó una categoría activa.");
                }

                var suggested = aiRequest.OpenIncidents.FirstOrDefault(i => i.Id == ai.SuggestedIncidentId);
                if (suggested is not null)
                {
                    parts.Add($"Incidente sugerido por la IA: {suggested.Code}.");
                }
            }

            return string.Join(" ", parts);
        }

        private static List<FieldErrorDto> Validate(ReportIntakeRequestDto request, out SourceTypes channel)
        {
            var errors = new List<FieldErrorDto>();

            if (!Enum.TryParse(request.SourceChannel, ignoreCase: true, out channel) || !Enum.IsDefined(channel))
            {
                errors.Add(new FieldErrorDto("SourceChannel", "El canal de origen no es válido."));
            }

            if (string.IsNullOrWhiteSpace(request.Comment))
            {
                errors.Add(new FieldErrorDto("Comment", "Cuéntanos qué pasó."));
            }
            else if (request.Comment.Trim().Length > MaxCommentLength)
            {
                errors.Add(new FieldErrorDto("Comment", $"El comentario no puede pasar de {MaxCommentLength} caracteres."));
            }

            if (request.Subject?.Trim().Length > MaxSubjectLength)
            {
                errors.Add(new FieldErrorDto("Subject", $"El asunto no puede pasar de {MaxSubjectLength} caracteres."));
            }

            var email = request.ContactEmail?.Trim();
            if (!string.IsNullOrEmpty(email) && (email.Length > MaxEmailLength || !new EmailAddressAttribute().IsValid(email)))
            {
                errors.Add(new FieldErrorDto("ContactEmail", "Escribe un correo válido."));
            }

            if (request.ExternalId?.Trim().Length > MaxExternalIdLength)
            {
                errors.Add(new FieldErrorDto("ExternalId", "El identificador externo es demasiado largo."));
            }

            var url = request.SourceUrl?.Trim();
            if (!string.IsNullOrEmpty(url)
                && (url.Length > MaxSourceUrlLength
                    || !Uri.TryCreate(url, UriKind.Absolute, out var uri)
                    || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)))
            {
                errors.Add(new FieldErrorDto("SourceUrl", "El enlace de origen no es una URL válida."));
            }

            return errors;
        }

        private static string? NullIfBlank(string? value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}