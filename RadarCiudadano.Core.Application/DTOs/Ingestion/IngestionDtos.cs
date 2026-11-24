namespace RadarCiudadano.Core.Application.DTOs.Ingestion
{
    // Lo que un lector necesita para leer una fuente.
    public record SourceReadRequest(
        int SourceId,
        int InstitutionId,
        string InstitutionName,
        string? InstitutionAcronym,
        string ParametersJson,
        DateTime? LastExecutionUtc);

    // Un mensaje / comentario / noticia ya normalizado, listo para IReportIntakeService.
    // AckToken: dato opcional del lector para marcar el elemento como procesado (IMAP: UID).
    // Ignore: el lector lo descartó (autorrespuesta, lista de correo...); se marca como procesado sin crear reporte.
    public record IngestItem(
        string ExternalId,
        string? Subject,
        string Comment,
        string? SourceUrl = null,
        string? ContactEmail = null,
        string? AckToken = null,
        bool Ignore = false);

    // Comentario de una red social. Sin autor a propósito: no se guardan datos personales.
    public record SocialComment(string ExternalId, string Text, string? Url, DateTime PublishedAtUtc);
}
