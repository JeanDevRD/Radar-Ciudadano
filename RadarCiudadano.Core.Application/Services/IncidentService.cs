using AutoMapper;
using RadarCiudadano.Core.Application.DTOs.Incident;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Domain.Entities;
using RadarCiudadano.Core.Domain.Interfaces;

namespace RadarCiudadano.Core.Application.Services
{
    public class IncidentService : BaseServices<Incident, IncidentDto>, IIncidentService
    {
        public IncidentService(IIncidentRepository repository, IMapper map) : base(map, repository)
        {
        }
        public async Task<List<IncidentDto>> GetAllQueryWithInclude()
        {
            try
            {
                var entities = await GetAllQueryWithInclude(new List<string> { "Reports", "Institution" });
                if (entities == null)
                {
                    return new List<IncidentDto>();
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
