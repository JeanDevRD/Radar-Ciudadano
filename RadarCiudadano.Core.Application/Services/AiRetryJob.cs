using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Domain.Common.Enums;
using RadarCiudadano.Core.Domain.Entities;
using RadarCiudadano.Core.Domain.Interfaces;

namespace RadarCiudadano.Core.Application.Services
{
    // M3: reprocesa cada 10 minutos los reportes que quedaron en PendingClassification
    // porque la IA no respondió a tiempo en el intake original. El ciudadano nunca
    // percibe la falla y ningún reporte se pierde.
    public class AiRetryJob : BackgroundService
    {
        private static readonly TimeSpan Interval = TimeSpan.FromMinutes(10);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<AiRetryJob> _logger;

        public AiRetryJob(IServiceScopeFactory scopeFactory, ILogger<AiRetryJob> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(Interval);

            await RunOnceAsync(stoppingToken);   // primer intento al arrancar, sin esperar 10 min

            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await RunOnceAsync(stoppingToken);
            }
        }

        private async Task RunOnceAsync(CancellationToken cancellationToken)
        {
            using var scope = _scopeFactory.CreateScope();
            var reports = scope.ServiceProvider.GetRequiredService<IReportRepository>();
            var histories = scope.ServiceProvider.GetRequiredService<IReportHistoryRepository>();
            var contextFactory = scope.ServiceProvider.GetRequiredService<IAiClassificationContextFactory>();
            var classifier = scope.ServiceProvider.GetRequiredService<IAiClassifier>();
            var audit = scope.ServiceProvider.GetRequiredService<IAuditLogService>();

            List<Report> pending;
            try
            {
                pending = await reports.GetPendingClassificationAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "AiRetryJob no pudo leer los reportes pendientes de clasificación.");
                return;
            }

            if (pending.Count == 0)
            {
                return;
            }

            _logger.LogInformation("AiRetryJob: reprocesando {Count} reportes pendientes de clasificación.", pending.Count);

            foreach (var report in pending)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    break;
                }

                try
                {
                    await RetryOneAsync(report, reports, histories, contextFactory, classifier, audit, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "AiRetryJob falló al reprocesar el reporte {TrackingCode}.", report.TrackingCode);
                }
            }
        }

        private static async Task RetryOneAsync(
            Report report,
            IReportRepository reports,
            IReportHistoryRepository histories,
            IAiClassificationContextFactory contextFactory,
            IAiClassifier classifier,
            IAuditLogService audit,
            CancellationToken cancellationToken)
        {
            var request = await contextFactory.BuildAsync(report.InstitutionId, report.Subject, report.OriginalComment);
            var result = await classifier.ClassifyAsync(request, cancellationToken);

            if (!result.Success)
            {
                return;   // sigue pendiente; se reintenta en la próxima corrida
            }

            var previousStatus = report.Status;

            report.CategoryId = result.CategoryId;
            report.AreaId = result.AreaId;
            report.Sentiment = result.Sentiment?.ToString();
            report.Priority = result.Priority?.ToString();
            report.AiSummary = result.Summary;
            report.Keywords = result.Keywords;
            report.Status = ReportStatus.Open.ToString();
            report.LastModifiedDate = DateTime.UtcNow;
            report.SuggestedIncidentId = result.SuggestedIncidentId;

            await reports.UpdateAsync(report, report.Id);

            var suggested = result.SuggestedIncidentId is int incidentId
                ? request.OpenIncidents.FirstOrDefault(i => i.Id == incidentId)
                : null;

            await histories.AddAsync(new ReportHistory
            {
                Id = 0,
                ReportId = report.Id,
                UserId = null,
                ReportDate = DateTime.UtcNow,
                ActionPerformed = "Reclasificado por IA",
                PreviousStatus = previousStatus,
                NewStatus = report.Status,
                Observations = suggested is null ? null : $"Incidente sugerido por la IA: {suggested.Code}.",
                IpAddress = null,
                IsPublicResponse = false
            });

            await audit.LogAsync("Reclasificación de reporte por IA", "Report", report.Id.ToString(),
                $"Código: {report.TrackingCode}", institutionId: report.InstitutionId);
        }
    }
}