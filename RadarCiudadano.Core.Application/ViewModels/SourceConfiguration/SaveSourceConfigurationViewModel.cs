using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace RadarCiudadano.Core.Application.ViewModels.SourceConfiguration
{
    public class SaveSourceConfigurationViewModel
    {
        public int Id { get; set; }

        [Display(Name = "Institución")]
        public int InstitutionId { get; set; }

        [Required(ErrorMessage = "Ingresa el nombre de la fuente.")]
        [StringLength(100, ErrorMessage = "El nombre no puede pasar de {1} caracteres.")]
        [Display(Name = "Nombre")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Selecciona el tipo de fuente.")]
        [Display(Name = "Tipo de fuente")]
        public string SourceType { get; set; } = string.Empty;

        [Range(1, 1440, ErrorMessage = "La frecuencia debe estar entre {1} y {2} minutos.")]
        [Display(Name = "Frecuencia (minutos)")]
        public int ExtractionFrequencyMinutes { get; set; } = 15;

        [Display(Name = "Activa")]
        public bool IsActive { get; set; } = true;

        // Campos propios del tipo, por clave ("host", "apiKey"...). Se pintan según la definición del tipo.
        public Dictionary<string, string?> Values { get; set; } = new();
    }
}
