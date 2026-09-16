using RadarCiudadano.Core.Application.DTOs.Area;
using RadarCiudadano.Core.Domain.Entities;

namespace RadarCiudadano.Core.Application.Interfaces
{
    public interface IAreaService : IBaseServices<Area, AreaDto>
    {
        Task<List<AreaDto>> GetAllQueryWithInclude();
    }
}
