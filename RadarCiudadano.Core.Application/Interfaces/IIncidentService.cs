
using RadarCiudadano.Core.Application.DTOs.Incident;
using RadarCiudadano.Core.Domain.Entities;

namespace RadarCiudadano.Core.Application.Interfaces
{
    public interface IIncidentService : IBaseServices<Incident, IncidentDto>
    {
        public Task<List<IncidentDto>> GetAllQueryWithInclude();
    }
}
