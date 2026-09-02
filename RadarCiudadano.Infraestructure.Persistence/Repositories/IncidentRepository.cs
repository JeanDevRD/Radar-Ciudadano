using RadarCiudadano.Core.Domain.Entities;
using RadarCiudadano.Core.Domain.Interfaces;
using RadarCiudadano.Infraestructure.Persistence.Context;

namespace RadarCiudadano.Infraestructure.Persistence.Repositories
{
    public class IncidentRepository : BaseRepository<Incident>, IIncidentRepository
    {
        public IncidentRepository(RadarCiudadanoContext context) : base(context)
        {
        }
    }
}
