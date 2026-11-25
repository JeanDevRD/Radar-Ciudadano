using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace RadarCiudadano.Core.Application.ViewModels.AuditLog
{
    public class AuditLogFilterViewModel
    {
        [Display(Name = "Usuario")]
        public string? UserId { get; set; }

        // No se llama "Action": ese nombre choca con la ruta de MVC y rompe los enlaces de paginación.
        [Display(Name = "Tipo de acción")]
        public string? ActionType { get; set; }

        [Display(Name = "Desde")]
        public DateOnly? From { get; set; }

        [Display(Name = "Hasta")]
        public DateOnly? To { get; set; }
    }
}
