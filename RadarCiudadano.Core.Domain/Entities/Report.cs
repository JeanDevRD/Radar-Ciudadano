using RadarCiudadano.Core.Domain.Common;

namespace RadarCiudadano.Core.Domain.Entities
{
    public class Report : BaseEntityId<int>
    {
        public required string TrackingCode { get; set; }
        public required int InstitutionId { get; set; }
        public Institution? Institution { get; set; }

        public int? AreaId { get; set; }
        public Area? Area { get; set; }

        public int? CategoryId { get; set; }
        public Category? Category { get; set; }

        public int? IncidentId { get; set; }
        public Incident? Incident { get; set; }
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

        // NUEVO: asignación del reporte y métricas de SLA.

        public string? AssignedUserId { get; set; }
        public DateTime? FirstResponseDate { get; set; }
        public DateTime? ClosedDate { get; set; }

        // NUEVO — OPCIONAL (nullable): enlace de vuelta al contenido original,
        // solo aplica a reportes creados desde RSS o redes sociales; en
        // formulario web, correo o API queda en null. Al escribir la
        // configuración EF Core, no marcar con IsRequired() (sugerido
        // HasMaxLength(500)).
        public string? SourceUrl { get; set; }

        public bool IsDeleted { get; set; }


        // NUEVO: adjunto único (MVP — máximo un archivo por reporte).
        public string? AttachmentFileName { get; set; }
        public string? AttachmentStoredFileName { get; set; }
        public string? AttachmentContentType { get; set; }
        public long? AttachmentSizeBytes { get; set; }


        public DateTime RegistrationDate { get; set; }
        public DateTime? LastModifiedDate { get; set; }

        public ICollection<ReportHistory> ReportHistories { get; set; } = [];
    }
}