using RadarCiudadano.Core.Domain.Entities;

namespace RadarCiudadano.Core.Domain.Interfaces
{
    public interface IReportRepository : IBaseRepository<Report>
    {
        Task<bool> ExistsByExternalIdAsync(int institutionId, string externalId);
        Task<bool> TrackingCodeExistsAsync(string trackingCode);
        Task<List<Report>> GetPendingClassificationAsync();
        Task<Report?> GetByTrackingCodeAsync(string trackingCode);
        Task<Report?> GetDetailAsync(int id);
    }
}