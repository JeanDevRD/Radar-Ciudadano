using RadarCiudadano.Core.Application.DTOs.Report;
using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.DTOs.ReportHistory
{
    public class ReportHistoryDto
    {
        public required int Id { get; set; }
        public required int ReportId { get; set; }
        public ReportDto? Report { get; set; }

        public string? UserId { get; set; }
        public DateTime ReportDate { get; set; }

        public required string ActionPerformed { get; set; }
        public string? PreviousStatus { get; set; }
        public string? NewStatus { get; set; }
        public string? Observations { get; set; }

        public string? IpAddress { get; set; }
        public bool IsPublicResponse { get; set; }
    }
}
