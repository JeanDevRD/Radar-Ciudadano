using RadarCiudadano.Core.Application.DTOs.Institution;
using RadarCiudadano.Core.Application.DTOs.Report;

namespace RadarCiudadano.Core.Application.DTOs.Incident
{
    public class IncidentDto
    {
        public required int Id { get; set; }
        public required string IncidentCode { get; set; }
        public required int InstitutionId { get; set; }
        public InstitutionDto? Institution { get; set; }

        public required string Title { get; set; }
        public required string Status { get; set; }

        public DateTime OpeningDate { get; set; }
        public DateTime? ClosingDate { get; set; }

        public ICollection<ReportDto> Reports { get; set; } = [];
    }
}
