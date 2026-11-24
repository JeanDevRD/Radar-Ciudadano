using RadarCiudadano.Core.Application.DTOs.Report;
using RadarCiudadano.Core.Domain.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.Interfaces
{
    public interface IReportQueryService
    {
        Task<PageResult<ReportListItemDto>> GetPagedAsync(ReportFilterDto filter, int page, int pageSize);
        Task<ReportDetailDto?> GetDetailAsync(int id, int institutionId);
        Task<ReportAttachmentDto?> GetAttachmentAsync(int reportId, int institutionId);
    }
}
