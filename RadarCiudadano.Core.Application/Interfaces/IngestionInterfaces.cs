using RadarCiudadano.Core.Application.DTOs.Ingestion;

namespace RadarCiudadano.Core.Application.Interfaces
{
    // Un lector por tipo de fuente (Email, Rss, YouTube...). Type coincide con el enum SourceTypes.
    public interface ISourceReader
    {
        string Type { get; }

        Task<IReadOnlyList<IngestItem>> FetchAsync(SourceReadRequest request, CancellationToken ct);

        // Se llama después de crear los reportes. Solo IMAP lo usa (marcar como leídos).
        Task AcknowledgeAsync(SourceReadRequest request, IReadOnlyList<IngestItem> processed, CancellationToken ct)
            => Task.CompletedTask;
    }

    // Una clase por red social. Para agregar otra: implementar esto, registrar un SocialSourceReader y
    // agregar el valor al enum SourceTypes + su definición de formulario.
    public interface ISocialConnector
    {
        string Type { get; }

        Task<IReadOnlyList<SocialComment>> FetchCommentsAsync(SourceReadRequest request, CancellationToken ct);
    }

    public interface ISourceIngestionService
    {
        // Fuentes activas cuya frecuencia ya se cumplió.
        Task<IReadOnlyList<int>> GetDueSourceIdsAsync();

        // Lee una fuente y envía cada elemento nuevo a IReportIntakeService. Nunca lanza por fallos de la fuente.
        Task RunSourceAsync(int sourceId, CancellationToken ct);
    }
}
