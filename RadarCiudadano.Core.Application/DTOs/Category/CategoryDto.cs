using RadarCiudadano.Core.Application.DTOs.Institution;
using RadarCiudadano.Core.Application.DTOs.Report;

namespace RadarCiudadano.Core.Application.DTOs.Category
{
    public class CategoryDto
    {
        public required int Id { get; set; }
        public required int InstitutionId { get; set; }
        public InstitutionDto? Institution { get; set; }

        public required string Name { get; set; }

        public string? Description { get; set; }
        public bool IsActive { get; set; }

        public ICollection<ReportDto> Reports { get; set; } = [];
    }
}
