using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.DTOs.Report
{
    public class AssignReportDto
    {
        public required int AreaId { get; set; }
        public string? AssignedUserId { get; set; }

        // Enlace absoluto al detalle: lo arma el controlador y va en el correo al gestor.
        public required string DetailUrl { get; set; }
    }
}
