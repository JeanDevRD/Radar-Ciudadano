using RadarCiudadano.Core.Application.DTOs.Incident;
using RadarCiudadano.Core.Domain.Common;
using System.ComponentModel.DataAnnotations;

namespace RadarCiudadano.Core.Application.ViewModels.Incident
{
    public class IncidentFilterViewModel
    {
        [Display(Name = "Estado")]
        public string? Status { get; set; }

        [StringLength(100, ErrorMessage = "La búsqueda no puede pasar de {1} caracteres.")]
        [Display(Name = "Buscar")]
        public string? SearchTerm { get; set; }
    }

    public class IncidentIndexViewModel
    {
        public required PageResult<IncidentListItemDto> Incidents { get; set; }
        public required IncidentFilterViewModel Filter { get; set; }
    }

    public class SaveIncidentViewModel
    {
        [Required(ErrorMessage = "Escribe el título del incidente.")]
        [StringLength(250, ErrorMessage = "El título no puede pasar de {1} caracteres.")]
        [Display(Name = "Título")]
        public string Title { get; set; } = string.Empty;

        public List<int> ReportIds { get; set; } = [];
    }
}
