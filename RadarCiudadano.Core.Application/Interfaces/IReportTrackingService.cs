
using RadarCiudadano.Core.Application.DTOs.Report;

namespace RadarCiudadano.Core.Application.Interfaces
{
    public interface IReportTrackingService
    {
        Task<PublicReportTrackingDto?> GetByCodeAsync(string trackingCode);
    }
}
