namespace RadarCiudadano.Core.Application.DTOs.Report
{
    public class ReportDetailDto
    {
        public required int Id { get; set; }
        public required string TrackingCode { get; set; }
        public DateTime RegistrationDate { get; set; }
        public DateTime? LastModifiedDate { get; set; }
        public DateTime? FirstResponseDate { get; set; }
        public DateTime? ClosedDate { get; set; }

        public required string InstitutionName { get; set; }
        public required string SourceChannel { get; set; }
        public string? SourceUrl { get; set; }
        public string? Subject { get; set; }
        public required string OriginalComment { get; set; }   // solo lectura (RN-03)
        public required string Status { get; set; }

        public bool IsAnonymous { get; set; }
        public string? ContactEmail { get; set; }   // null si el reporte es anónimo
        public bool HasContactEmail { get; set; }   // habilitará "Enviar por correo" en las respuestas (9.7)

        public int? AreaId { get; set; }
        public string? AreaName { get; set; }
        public int? CategoryId { get; set; }
        public string? CategoryName { get; set; }
        public string? Priority { get; set; }
        public string? Sentiment { get; set; }
        public string? AiSummary { get; set; }
        public string? Keywords { get; set; }

        public string? AssignedUserId { get; set; }
        public string? AssignedUserName { get; set; }

        public int? IncidentId { get; set; }
        public string? IncidentCode { get; set; }
        public string? IncidentTitle { get; set; }
        public int? SuggestedIncidentId { get; set; }
        public string? SuggestedIncidentCode { get; set; }
        public string? SuggestedIncidentTitle { get; set; }

        public bool HasAttachment { get; set; }
        public string? AttachmentFileName { get; set; }
        public long? AttachmentSizeBytes { get; set; }

        public List<ReportHistoryRowDto> History { get; set; } = [];
    }

    
}