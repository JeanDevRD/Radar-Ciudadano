using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace RadarCiudadano.Core.Application.ViewModels.Report
{
    public class ReportFilterViewModel
    {
        [Display(Name = "Área")]
        public int? AreaId { get; set; }

        [Display(Name = "Categoría")]
        public int? CategoryId { get; set; }

        [Display(Name = "Prioridad")]
        public string? Priority { get; set; }

        [Display(Name = "Sentimiento")]
        public string? Sentiment { get; set; }

        [Display(Name = "Estado")]
        public string? Status { get; set; }

        [Display(Name = "Fuente")]
        public string? SourceChannel { get; set; }

        [Display(Name = "Desde")]
        public DateOnly? From { get; set; }

        [Display(Name = "Hasta")]
        public DateOnly? To { get; set; }

        [StringLength(100, ErrorMessage = "La búsqueda no puede pasar de {1} caracteres.")]
        [Display(Name = "Buscar")]
        public string? SearchTerm { get; set; }
    }
}
