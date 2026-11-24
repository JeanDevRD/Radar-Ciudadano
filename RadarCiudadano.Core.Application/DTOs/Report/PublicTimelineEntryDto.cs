using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.DTOs.Report
{
    public class PublicTimelineEntryDto
    {
        public required string StatusLabel { get; set; }
        public DateTime Date { get; set; }
    }
}
