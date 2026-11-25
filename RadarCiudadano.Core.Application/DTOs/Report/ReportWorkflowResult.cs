using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.DTOs.Report
{
    public record ReportWorkflowResult(bool Success, string? Error = null, bool NotFound = false)
    {
        public static ReportWorkflowResult Ok() => new(true);
        public static ReportWorkflowResult Fail(string error) => new(false, error);
        public static ReportWorkflowResult Missing() => new(false, "El reporte no existe.", true);
    }
}
