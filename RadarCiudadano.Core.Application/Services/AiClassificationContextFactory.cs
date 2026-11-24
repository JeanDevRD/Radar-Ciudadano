using Microsoft.Extensions.Logging;
using RadarCiudadano.Core.Application.DTOs.Ai;
using RadarCiudadano.Core.Application.Interfaces;

namespace RadarCiudadano.Core.Application.Services
{
    // RN-09: solo categorías y áreas activas de la institución.
    // Reutilizado por ReportIntakeService (clasificación inicial) y AiRetryJob (reintentos).
    public class AiClassificationContextFactory : IAiClassificationContextFactory
    {
        private readonly ICategoryService _categories;
        private readonly IAreaService _areas;
        private readonly IIncidentQuery _incidentQuery;
        private readonly ILogger<AiClassificationContextFactory> _logger;

        public AiClassificationContextFactory(
            ICategoryService categories,
            IAreaService areas,
            IIncidentQuery incidentQuery,
            ILogger<AiClassificationContextFactory> logger)
        {
            _categories = categories;
            _areas = areas;
            _incidentQuery = incidentQuery;
            _logger = logger;
        }

        public async Task<AiClassificationRequest> BuildAsync(int institutionId, string? subject, string comment)
        {
            var categories = (await _categories.GetAllByInstitution(institutionId))
                .Where(c => c.IsActive)
                .Select(c => new AiCategoryOption(c.Id, c.Name, c.Description))
                .ToList();

            var areas = (await _areas.GetAllByInstitution(institutionId))
                .Where(a => a.IsActive)
                .Select(a => new AiAreaOption(a.Id, a.Name))
                .ToList();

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
    }
}