using RadarCiudadano.Core.Application.DTOs.Report;
using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.Interfaces
{
    public interface IReportIntakeService
    {
        Task<ReportIntakeResultDto> CreateAsync(ReportIntakeRequestDto request, CancellationToken cancellationToken = default);
    }
}
