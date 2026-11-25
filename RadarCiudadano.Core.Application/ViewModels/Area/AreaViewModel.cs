using System.ComponentModel.DataAnnotations;

namespace RadarCiudadano.Core.Application.ViewModels.Area
{
    public class AreaViewModel
    {
        public int Id { get; set; }

        public int InstitutionId { get; set; }

        [Required(ErrorMessage = "Ingresa el nombre del área.")]
        [StringLength(150, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre {2} y {1} caracteres.")]
        [Display(Name = "Nombre")]
        public string Name { get; set; } = string.Empty;

        [Display(Name = "Activa")]
        public bool IsActive { get; set; } = true;
    }
}
