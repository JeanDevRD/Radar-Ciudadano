using Microsoft.EntityFrameworkCore;
using RadarCiudadano.Core.Domain.Entities;
using RadarCiudadano.Core.Domain.Interfaces;
using RadarCiudadano.Infraestructure.Persistence.Context;

namespace RadarCiudadano.Infraestructure.Persistence.Repositories
{
    public class ReportRepository : BaseRepository<Report>, IReportRepository
    {   private readonly RadarCiudadanoContext _context;
        public ReportRepository(RadarCiudadanoContext context) : base(context)
        {
            _context = context;
        }

        public Task<bool> ExistsByExternalIdAsync(int institutionId, string externalId)
        {
            return _context.Reports.IgnoreQueryFilters().AnyAsync(r => r.InstitutionId == institutionId && r.ExternalId == externalId);
        }


        public Task<bool> TrackingCodeExistsAsync(string trackingCode)
        {
            return _context.Reports.IgnoreQueryFilters().AnyAsync(r => r.TrackingCode == trackingCode);
        }
    }
}

