using RadarCiudadano.Core.Application.DTOs.Area;
using RadarCiudadano.Core.Application.DTOs.Category;
using RadarCiudadano.Core.Application.DTOs.Incident;
using RadarCiudadano.Core.Application.DTOs.Report;
using RadarCiudadano.Core.Application.DTOs.SourceConfiguration;

namespace RadarCiudadano.Core.Application.DTOs.Institution
{
    public class InstitutionDto
    {
        public required int Id { get; set; }
        public required string Name { get; set; } = string.Empty;
        public string? Acronym { get; set; }
        public string? LogoUrl { get; set; }
        public bool IsActive { get; set; }
        public DateTime RegistrationDate { get; set; }

        public ICollection<AreaDto> Areas { get; set; } = [];
        public ICollection<CategoryDto> Categories { get; set; } = [];
        public ICollection<IncidentDto> Incidents { get; set; } = [];
        public ICollection<ReportDto> Reports { get; set; } = [];
        public ICollection<SourceConfigurationDto> SourceConfigurations { get; set; } = [];
    }
}
