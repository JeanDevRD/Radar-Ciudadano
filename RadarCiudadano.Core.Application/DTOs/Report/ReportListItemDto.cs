using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.DTOs.Report
{
    public class ReportListItemDto
    {
        public required int Id { get; set; }
        public required string TrackingCode { get; set; }
        public DateTime RegistrationDate { get; set; }
        public string? Subject { get; set; }
        public string? AiSummary { get; set; }
        public required string CommentPreview { get; set; }
        public string? CategoryName { get; set; }
        public string? AreaName { get; set; }
        public string? Priority { get; set; }
        public string? Sentiment { get; set; }
        public required string Status { get; set; }
        public required string SourceChannel { get; set; }
        public bool HasAttachment { get; set; }
    }
}
