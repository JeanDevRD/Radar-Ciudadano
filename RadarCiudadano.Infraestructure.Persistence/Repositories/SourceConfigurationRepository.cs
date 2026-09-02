using RadarCiudadano.Core.Domain.Entities;
using RadarCiudadano.Core.Domain.Interfaces;
using RadarCiudadano.Infraestructure.Persistence.Context;

namespace RadarCiudadano.Infraestructure.Persistence.Repositories
{
    public class SourceConfigurationRepository : BaseRepository<SourceConfiguration>, ISourceConfigurationRepository
    {
        public SourceConfigurationRepository(RadarCiudadanoContext context) : base(context)
        {
        }
    }
}
