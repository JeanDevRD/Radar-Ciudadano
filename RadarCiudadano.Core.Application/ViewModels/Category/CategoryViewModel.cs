using RadarCiudadano.Core.Application.DTOs.Institution;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace RadarCiudadano.Core.Application.ViewModels.Category
{
    public class CategoryViewModel
    {
        public required int Id { get; set; }
        public required int InstitutionId { get; set; }

        [Required(ErrorMessage = "Ingresa el nombre de la categoría.")]
        [StringLength(150, ErrorMessage = "El nombre no puede pasar de {1} caracteres.")]
        [Display(Name = "Nombre")]
        public string Name { get; set; } = string.Empty;

        // La descripción se incluye en el prompt de la IA, por eso conviene que sea clara.
        [StringLength(500, ErrorMessage = "La descripción no puede pasar de {1} caracteres.")]
        [Display(Name = "Descripción")]
        public string? Description { get; set; }
        public bool IsActive { get; set; }
    }
}
