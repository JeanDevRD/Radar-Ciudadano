using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RadarCiudadano.Core.Application.DTOs.Ingestion;
using RadarCiudadano.Core.Application.DTOs.Report;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Domain.Common.Enums;
using RadarCiudadano.Core.Domain.Interfaces;
using System.Security.Cryptography;
using System.Text;

namespace RadarCiudadano.Core.Application.Services.Ingestion
{
    public class SourceIngestionService : ISourceIngestionService
    {
        private const int MaxItemsPerRun = 50;     // protege la cuota de la IA
        private const int MinCommentLength = 10;   // "demasiado cortos" se ignoran (documento, Módulo 4)
        private const int MaxCommentLength = 4000;
        private const int MaxSubjectLength = 250;
        private const int MaxUrlLength = 500;
        private const int MaxExternalIdLength = 200;
        private static readonly TimeSpan RunTimeout = TimeSpan.FromMinutes(3);

        private readonly ISourceConfigurationRepository _sources;
        private readonly IInstitutionRepository _institutions;
        private readonly IEnumerable<ISourceReader> _readers;
        private readonly IReportIntakeService _intake;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<SourceIngestionService> _logger;

        public SourceIngestionService(
            ISourceConfigurationRepository sources,
            IInstitutionRepository institutions,
            IEnumerable<ISourceReader> readers,
            IReportIntakeService intake,
            IServiceScopeFactory scopeFactory,
            ILogger<SourceIngestionService> logger)
        {
            _sources = sources;
            _institutions = institutions;
            _readers = readers;
            _intake = intake;
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        public async Task<IReadOnlyList<int>> GetDueSourceIdsAsync()
        {
            var now = DateTime.UtcNow;
            var all = await _sources.GetAllListAsync();

            return all
                .Where(s => s.IsActive
                            && (s.LastExecution is null
                                || s.LastExecution.Value.AddMinutes(s.ExtractionFrequencyMinutes) <= now))
                .Select(s => s.Id)
                .ToList();
        }

        public async Task RunSourceAsync(int sourceId, CancellationToken ct)
        {
            var source = await _sources.GetByIdAsync(sourceId);
            if (source is null || !source.IsActive)
            {
                return;
            }

            var startedAt = DateTime.UtcNow;

            try
            {
                await ProcessAsync(source.Id, source.InstitutionId, source.SourceType, source.ParametersJson,
                    source.LastExecution, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;   // la app se está apagando: no se marca la ejecución
            }
            catch (Exception ex)
            {
                // Un error en una fuente se registra y no detiene a las demás.
                _logger.LogError(ex, "Falló la ingesta de la fuente {SourceId} ({SourceType}).", source.Id, source.SourceType);
            }

            // Se guarda la hora de INICIO: lo publicado durante la lectura entra en la siguiente.
            await TouchAsync(source.Id, startedAt);
        }

        private async Task ProcessAsync(int sourceId, int institutionId, string sourceType, string? parametersJson,
            DateTime? lastExecution, CancellationToken ct)
        {
            var institution = await _institutions.GetByIdAsync(institutionId);
            if (institution is null || !institution.IsActive)
            {
                return;
            }

            var reader = _readers.FirstOrDefault(r => string.Equals(r.Type, sourceType, StringComparison.OrdinalIgnoreCase));
            if (reader is null)
            {
                _logger.LogWarning("No hay lector de ingesta para el tipo {SourceType} (fuente {SourceId}).", sourceType, sourceId);
                return;
            }

            var request = new SourceReadRequest(sourceId, institution.Id, institution.Name, institution.Acronym,
                parametersJson ?? "{}", lastExecution);

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(RunTimeout);

            var items = await reader.FetchAsync(request, timeout.Token);

            var processed = new List<IngestItem>();
            int created = 0, duplicates = 0, invalid = 0, skipped = 0;

            foreach (var item in items.Take(MaxItemsPerRun))
            {
                timeout.Token.ThrowIfCancellationRequested();

                var comment = Cut(item.Comment?.Trim() ?? string.Empty, MaxCommentLength);

                if (item.Ignore || string.IsNullOrWhiteSpace(item.ExternalId) || comment.Length < MinCommentLength)
                {
                    skipped++;
                    processed.Add(item);
                    continue;
                }

                try
                {
                    var result = await _intake.CreateAsync(new ReportIntakeRequestDto
                    {
                        InstitutionId = institution.Id,
                        SourceChannel = sourceType,
                        Subject = string.IsNullOrWhiteSpace(item.Subject) ? null : Cut(item.Subject.Trim(), MaxSubjectLength),
                        Comment = comment,
                        IsAnonymous = false,
                        ContactEmail = item.ContactEmail,
                        ExternalId = NormalizeExternalId(item.ExternalId),
                        SourceUrl = item.SourceUrl is { Length: <= MaxUrlLength } ? item.SourceUrl : null
                    }, timeout.Token);

                    switch (result.Outcome)
                    {
                        case ReportIntakeOutcome.Created: created++; break;
                        case ReportIntakeOutcome.Duplicate: duplicates++; break;
                        default: invalid++; break;
                    }

                    processed.Add(item);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // No se marca como procesado: se reintenta en la próxima ejecución (la deduplicación evita repetidos).
                    _logger.LogError(ex, "No se pudo crear el reporte de un elemento de la fuente {SourceId}.", sourceId);
                }
            }

            await reader.AcknowledgeAsync(request, processed, timeout.Token);

            _logger.LogInformation(
                "Ingesta de la fuente {SourceId} ({SourceType}): {Created} creados, {Duplicates} duplicados, {Invalid} inválidos, {Skipped} descartados.",
                sourceId, sourceType, created, duplicates, invalid, skipped);
        }

        // Scope propio: si un SaveChanges falló dentro de la ingesta, este contexto sigue limpio.
        private async Task TouchAsync(int sourceId, DateTime executedAt)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var repository = scope.ServiceProvider.GetRequiredService<ISourceConfigurationRepository>();

                var entity = await repository.GetByIdAsync(sourceId);
                if (entity is null)
                {
                    return;
                }

                entity.LastExecution = executedAt;
                await repository.UpdateAsync(entity, sourceId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "No se pudo actualizar LastExecution de la fuente {SourceId}.", sourceId);
            }
        }

        private static string Cut(string value, int max) => value.Length <= max ? value : value[..max];

        // ExternalId admite 200 caracteres; un Message-ID largo se reemplaza por su hash (estable entre ejecuciones).
        private static string NormalizeExternalId(string id) =>
            id.Length <= MaxExternalIdLength
                ? id
                : "h:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(id)));
    }
}
