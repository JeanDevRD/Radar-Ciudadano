using RadarCiudadano.Core.Application.DTOs.Incident;
using RadarCiudadano.Core.Domain.Common;

namespace RadarCiudadano.Core.Application.Interfaces
{
    public interface IIncidentQueryService
    {
        Task<PageResult<IncidentListItemDto>> GetPagedAsync(IncidentFilterDto filter, int page, int pageSize);
        Task<IncidentDetailDto?> GetDetailAsync(int id, int institutionId);
        Task<List<IncidentReportRowDto>> GetReportsForSelectionAsync(IEnumerable<int> reportIds, int institutionId);
    }
}
