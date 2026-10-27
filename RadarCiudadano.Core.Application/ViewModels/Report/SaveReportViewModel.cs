using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace RadarCiudadano.Core.Application.ViewModels.Report
{
    public class SaveReportViewModel
    {
        [Required(ErrorMessage = "Selecciona una institución.")]
        [Display(Name = "Institución")]
        public int InstitutionId { get; set; }

        [StringLength(250, ErrorMessage = "El asunto no puede pasar de {1} caracteres.")]
        [Display(Name = "Asunto")]
        public string? Subject { get; set; }

        [Required(ErrorMessage = "Cuéntanos qué pasó.")]
        [StringLength(4000, MinimumLength = 20, ErrorMessage = "El comentario debe tener entre {2} y {1} caracteres.")]
        [Display(Name = "Comentario")]
        public string Comment { get; set; } = string.Empty;

        [Display(Name = "Enviar de forma anónima")]
        public bool IsAnonymous { get; set; }

        [EmailAddress(ErrorMessage = "Escribe un correo válido.")]
        [StringLength(200, ErrorMessage = "El correo no puede pasar de {1} caracteres.")]
        [Display(Name = "Correo de contacto")]
        public string? ContactEmail { get; set; }

        [Display(Name = "Adjunto")]
        public IFormFile? AttachmentFile { get; set; }

        // Campo trampa anti-spam: invisible para una persona; si un bot lo llena, se descarta el envío.
        public string? Website { get; set; }
    }
}
