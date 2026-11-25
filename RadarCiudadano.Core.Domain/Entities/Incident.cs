using RadarCiudadano.Core.Domain.Common;

namespace RadarCiudadano.Core.Domain.Entities
{
    public class Incident : BaseEntityId<int>
    {
        public required string IncidentCode { get; set; }
        public required int InstitutionId { get; set; }
        public Institution? Institution { get; set; }

        public required string Title { get; set; }
        public required string Status { get; set; }

        public DateTime OpeningDate { get; set; }
        public DateTime? ClosingDate { get; set; }

        public ICollection<Report> Reports { get; set; } = [];
    }
}