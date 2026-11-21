using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.DTOs.Report
{
    public record ReportActorDto(string UserId, int InstitutionId, string? IpAddress);

}
