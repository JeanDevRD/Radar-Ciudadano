using RadarCiudadano.Core.Application.DTOs.Area;
using RadarCiudadano.Core.Application.DTOs.Category;
using RadarCiudadano.Core.Application.DTOs.Incident;
using RadarCiudadano.Core.Application.DTOs.Institution;
using RadarCiudadano.Core.Application.DTOs.ReportHistory;

namespace RadarCiudadano.Core.Application.DTOs.Report
{
    public class ReportDto
    {
        public required int Id { get; set; }
        public required string TrackingCode { get; set; }
        public required int InstitutionId { get; set; }
        public InstitutionDto? Institution { get; set; }

        public int? AreaId { get; set; }
        public AreaDto? Area { get; set; }

        public int? CategoryId { get; set; }
        public CategoryDto? Category { get; set; }

        public int? IncidentId { get; set; }
        public IncidentDto? Incident { get; set; }

        public int? SuggestedIncidentId { get; set; }

        public string? ExternalId { get; set; }
        public string? Subject { get; set; }
        public required string SourceChannel { get; set; }
        public required string OriginalComment { get; set; }

        public string? Sentiment { get; set; }
        public string? Priority { get; set; }
        public string? AiSummary { get; set; }
        public string? Keywords { get; set; }

        public required string Status { get; set; }
        public bool IsAnonymous { get; set; }
        public string? ContactEmail { get; set; }

        public string? AssignedUserId { get; set; }
        public DateTime? FirstResponseDate { get; set; }
        public DateTime? ClosedDate { get; set; }

        public string? SourceUrl { get; set; }
        public bool IsDeleted { get; set; }

        public string? AttachmentFileName { get; set; }
        public string? AttachmentStoredFileName { get; set; }
        public string? AttachmentContentType { get; set; }
        public long? AttachmentSizeBytes { get; set; }

        public DateTime RegistrationDate { get; set; }
        public DateTime? LastModifiedDate { get; set; }

        public ICollection<ReportHistoryDto> ReportHistories { get; set; } = [];
    }
}
