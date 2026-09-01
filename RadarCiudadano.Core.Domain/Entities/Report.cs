using RadarCiudadano.Core.Domain.Common;

namespace RadarCiudadano.Core.Domain.Entities
{
    public class Report : BaseEntityId<int>
    {
        public required string TrackingCode { get; set; }
        public required int InstitutionId { get; set; }
        public Institution? Institution { get; set; }

        public int AreaId { get; set; }
        public Area? Area { get; set; }

        public int CategoryId { get; set; }
        public Category? Category { get; set; }

        public int IncidentId { get; set; }
        public Incident? Incident { get; set; }

        public string? ExternalId { get; set; }
        public required string OriginalComment { get; set; }

        public string? Sentiment { get; set; }
        public string? Priority { get; set; }

        public required string Status { get; set; }
        public bool IsAnonymous { get; set; }
        public DateTime RegistrationDate { get; set; }
        public ICollection<ReportHistory> ReportHistories { get; set; } = [];

    }
}
