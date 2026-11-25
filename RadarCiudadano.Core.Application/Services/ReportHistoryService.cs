using AutoMapper;
using RadarCiudadano.Core.Application.DTOs.ReportHistory;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Domain.Entities;
using RadarCiudadano.Core.Domain.Interfaces;

namespace RadarCiudadano.Core.Application.Services
{
    public class ReportHistoryService : BaseServices<ReportHistory, ReportHistoryDto>, IReportHistoryService
    {
        public ReportHistoryService(IReportHistoryRepository repository, IMapper map) : base(map, repository)
        {
        }

        public async Task<List<ReportHistoryDto>> GetAllQueryWithInclude()
        {
            try
            {
                var entities = await GetAllQueryWithInclude(new List<string> { "Report" });
                if (entities == null)
                {
                    return new List<ReportHistoryDto>();
                }
                return entities;
            }
            catch (Exception ex)
            {
                throw new Exception($"Error in GetAllQueryWithInclude: {ex.Message}");
            }
        }
    }
}
