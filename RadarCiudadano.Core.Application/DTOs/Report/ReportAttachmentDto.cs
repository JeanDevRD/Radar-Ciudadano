using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.DTOs.Report
{
    public class ReportAttachmentDto
    {
        public required string StoredFileName { get; set; }
        public required string FileName { get; set; }
    }
}
