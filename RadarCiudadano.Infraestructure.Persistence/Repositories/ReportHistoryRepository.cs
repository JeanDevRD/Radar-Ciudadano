using RadarCiudadano.Core.Domain.Entities;
using RadarCiudadano.Core.Domain.Interfaces;
using RadarCiudadano.Infraestructure.Persistence.Context;

namespace RadarCiudadano.Infraestructure.Persistence.Repositories
{
    public class ReportHistoryRepository : BaseRepository<ReportHistory>, IReportHistoryRepository
    {
        public ReportHistoryRepository(RadarCiudadanoContext context) : base(context)
        {
        }
    }
}
