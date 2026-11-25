using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.DTOs.Report
{
    public class ChangeReportStatusDto
    {
        public required string NewStatus { get; set; }
        public string? Observation { get; set; }
    }
}
