
namespace RadarCiudadano.Core.Application.DTOs.Report
{
    public class ReportIntakeRequestDto
    {
        public int InstitutionId { get; set; }
        public string SourceChannel { get; set; } = string.Empty;   // nombre de SourceTypes: WebForm, Email, Rss...
        public string? Subject { get; set; }
        public string Comment { get; set; } = string.Empty;
        public bool IsAnonymous { get; set; }
        public string? ContactEmail { get; set; }
        public string? ExternalId { get; set; }                      // Message-ID, id del artículo o del comentario
        public string? SourceUrl { get; set; }

    }
}
