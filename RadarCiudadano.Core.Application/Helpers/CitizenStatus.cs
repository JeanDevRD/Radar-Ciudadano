using RadarCiudadano.Core.Domain.Common.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.Helpers
{
    public static class CitizenStatus
    {
        public static string Label(string? status) => status switch
        {
            nameof(ReportStatus.PendingClassification) or nameof(ReportStatus.Open) => "Recibido",
            nameof(ReportStatus.UnderReview) => "En revisión",
            nameof(ReportStatus.Assigned) => "Asignado",
            nameof(ReportStatus.InProgress) => "En proceso",
            nameof(ReportStatus.Resolved) => "Resuelto",
            nameof(ReportStatus.Closed) => "Cerrado",
            _ => "En trámite"
        };
    }
}
