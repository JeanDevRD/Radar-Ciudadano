using RadarCiudadano.Core.Application.DTOs.Report;
using RadarCiudadano.Core.Domain.Entities;

namespace RadarCiudadano.Core.Application.Interfaces
{
    public interface IReportService : IBaseServices<Report, ReportDto>
    {
        Task<List<ReportDto>> GetAllQueryWithInclude();
    }
}
