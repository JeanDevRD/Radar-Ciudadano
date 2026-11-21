using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.DTOs.Report
{
    public class PublicResponseDto
    {
        public required string Message { get; set; }
        public DateTime Date { get; set; }
    }
}
