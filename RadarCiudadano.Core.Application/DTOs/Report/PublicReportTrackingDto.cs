using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.DTOs.Report
{
    public class PublicReportTrackingDto
    {
        public required string TrackingCode { get; set; }
        public required string InstitutionName { get; set; }
        public required string StatusLabel { get; set; }
        public DateTime RegistrationDate { get; set; }
        public DateTime LastUpdateDate { get; set; }
        public List<PublicTimelineEntryDto> Timeline { get; set; } = [];
        public List<PublicResponseDto> Responses { get; set; } = [];
    }
}
