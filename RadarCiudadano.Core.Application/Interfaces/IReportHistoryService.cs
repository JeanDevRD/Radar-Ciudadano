using RadarCiudadano.Core.Application.DTOs.ReportHistory;
using RadarCiudadano.Core.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.Interfaces
{
    public interface IReportHistoryService : IBaseServices<ReportHistory, ReportHistoryDto>
    {
        public Task<List<ReportHistoryDto>> GetAllQueryWithInclude();
    }
}
