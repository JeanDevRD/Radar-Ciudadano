using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.DTOs.Report
{
    public class ReportHistoryRowDto
    {
        public DateTime Date { get; set; }
        public required string UserName { get; set; }
        public required string Action { get; set; }
        public string? PreviousStatus { get; set; }
        public string? NewStatus { get; set; }
        public string? Observations { get; set; }
        public bool IsPublicResponse { get; set; }
    }
}
