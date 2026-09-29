using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace RadarCiudadano.Core.Application.ViewModels.User
{
    public class ForgotPasswordRequestViewModel
    {
        [Required(ErrorMessage = "Ingresa el correo de tu cuenta.")]
        [EmailAddress(ErrorMessage = "Escribe un correo válido.")]
        [StringLength(200, ErrorMessage = "El correo no puede pasar de {1} caracteres.")]
        [Display(Name = "Correo electrónico")]
        public required string Email { get; set; }

        public string? Origin { get; set; }
    }
}
