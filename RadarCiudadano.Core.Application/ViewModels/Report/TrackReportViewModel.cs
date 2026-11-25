using RadarCiudadano.Core.Application.DTOs.Report;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace RadarCiudadano.Core.Application.ViewModels.Report
{
    public class TrackReportViewModel
    {
        [Required(ErrorMessage = "Escribe tu código de seguimiento.")]
        [StringLength(50, ErrorMessage = "El código no puede pasar de {1} caracteres.")]
        [Display(Name = "Código de seguimiento")]
        public string TrackingCode { get; set; } = string.Empty;

        public bool Searched { get; set; }
        public PublicReportTrackingDto? Result { get; set; }
    }
}
