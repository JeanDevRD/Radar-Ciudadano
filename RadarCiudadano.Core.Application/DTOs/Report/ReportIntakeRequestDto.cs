
namespace RadarCiudadano.Core.Application.DTOs.Report
{
    public class ReportIntakeRequestDto
    {
        public int InstitutionId { get; set; }
        public string SourceChannel { get; set; } = string.Empty;
        public string? Subject { get; set; }
        public string Comment { get; set; } = string.Empty;
        public bool IsAnonymous { get; set; }
        public string? ContactEmail { get; set; }
        public string? ExternalId { get; set; }
        public string? SourceUrl { get; set; }

        public string? AttachmentFileName { get; set; }
        public string? AttachmentStoredFileName { get; set; }
        public string? AttachmentContentType { get; set; }
        public long? AttachmentSizeBytes { get; set; }

    }
}
