using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace RadarCiudadano.Core.Application.ViewModels.Institution
{
    public class InstitutionViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Ingresa el nombre de la institución.")]
        [StringLength(200, ErrorMessage = "El nombre no puede pasar de {1} caracteres.")]
        [Display(Name = "Nombre")]
        public string Name { get; set; } = string.Empty;

        [StringLength(20, ErrorMessage = "Las siglas no pueden pasar de {1} caracteres.")]
        [Display(Name = "Siglas")]
        public string? Acronym { get; set; }
        public string? LogoUrl { get; set; }

        [Display(Name = "Logo")]
        public IFormFile? LogoFile { get; set; }

        [Display(Name = "Activa")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Fecha de registro")]
        public DateTime RegistrationDate { get; set; }
    }
}
