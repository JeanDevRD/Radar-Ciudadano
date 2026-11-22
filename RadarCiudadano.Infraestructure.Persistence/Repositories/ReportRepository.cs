using Microsoft.EntityFrameworkCore;
using RadarCiudadano.Core.Domain.Common.Enums;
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

        public Task<List<Report>> GetPendingClassificationAsync()
        {
            return _context.Reports
               .Where(r => r.Status == ReportStatus.PendingClassification.ToString()).ToListAsync();

        }

        public Task<Report?> GetByTrackingCodeAsync(string trackingCode) =>
             _context.Reports
              .Include(r => r.Institution)
              .Include(r => r.ReportHistories)
              .AsNoTracking()
              .FirstOrDefaultAsync(r => r.TrackingCode == trackingCode);

        public Task<Report?> GetDetailAsync(int id) =>
             _context.Reports
               .Include(r => r.Institution)
               .Include(r => r.Area)
               .Include(r => r.Category)
               .Include(r => r.ReportHistories)
               .AsNoTracking()
               .FirstOrDefaultAsync(r => r.Id == id);

        public override Task<Report?> GetByIdAsync(int id) =>
    _context.Reports.FirstOrDefaultAsync(r => r.Id == id);
    }



}

