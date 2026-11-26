using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.DTOs.Report
{
    public class ReportFilterDto
    {
        public required int InstitutionId { get; set; }   // RN-07: siempre obligatorio
        public int? AreaId { get; set; }
        public int? CategoryId { get; set; }
        public string? Priority { get; set; }
        public string? Sentiment { get; set; }
        public string? Status { get; set; }
        public string? SourceChannel { get; set; }
        public DateTime? FromUtc { get; set; }
        public DateTime? ToUtcExclusive { get; set; }
        public string? SearchTerm { get; set; }
    }
}
