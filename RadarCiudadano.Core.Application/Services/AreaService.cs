using AutoMapper;
using RadarCiudadano.Core.Application.DTOs.Area;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Domain.Entities;
using RadarCiudadano.Core.Domain.Interfaces;

namespace RadarCiudadano.Core.Application.Services
{
    public class AreaService : BaseServices<Area, AreaDto>, IAreaService
    {
        public AreaService(IAreaRepository repository, IMapper map) : base(map, repository)
        {
    
        }

        
        public async Task<List<AreaDto>> GetAllQueryWithInclude()
        {
            try
            {
                var entities = await GetAllQueryWithInclude(["Reports", "Institution"]);
                if (entities == null)
                {
                    return new List<AreaDto>();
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
