using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RadarCiudadano.Core.Application.Interfaces;

namespace RadarCiudadano.Core.Application.Services.Ingestion
{
    // M4: cada minuto revisa qué fuentes ya cumplieron su ExtractionFrequencyMinutes y las ejecuta una por una,
    // cada una en su propio scope (un DbContext limpio por fuente).
    public class SourceIngestionJob : BackgroundService
    {
        private static readonly TimeSpan Tick = TimeSpan.FromMinutes(1);
        private static readonly TimeSpan StartupDelay = TimeSpan.FromSeconds(30);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<SourceIngestionJob> _logger;

        public SourceIngestionJob(IServiceScopeFactory scopeFactory, ILogger<SourceIngestionJob> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                await Task.Delay(StartupDelay, stoppingToken);   // deja que termine el arranque (seed, migraciones)
            }
            catch (OperationCanceledException)
            {
                return;
            }

            using var timer = new PeriodicTimer(Tick);

            do
            {
                await RunTickAsync(stoppingToken);
            }
            while (await WaitNextTickAsync(timer, stoppingToken));
        }

        private async Task RunTickAsync(CancellationToken ct)
        {
            IReadOnlyList<int> dueIds;

            try
            {
                using var scope = _scopeFactory.CreateScope();
                var service = scope.ServiceProvider.GetRequiredService<ISourceIngestionService>();
                dueIds = await service.GetDueSourceIdsAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SourceIngestionJob no pudo leer las fuentes pendientes.");
                return;
            }

            foreach (var sourceId in dueIds)
            {
                if (ct.IsCancellationRequested)
                {
                    break;
                }

                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var service = scope.ServiceProvider.GetRequiredService<ISourceIngestionService>();
                    await service.RunSourceAsync(sourceId, ct);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "SourceIngestionJob falló al ejecutar la fuente {SourceId}.", sourceId);
                }
            }
        }

        private static async Task<bool> WaitNextTickAsync(PeriodicTimer timer, CancellationToken ct)
        {
            try
            {
                return await timer.WaitForNextTickAsync(ct);
            }
            catch (OperationCanceledException)
            {
                return false;
            }
        }
    }
}
