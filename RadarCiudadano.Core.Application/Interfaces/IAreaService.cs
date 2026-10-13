using RadarCiudadano.Core.Application.DTOs.Area;
using RadarCiudadano.Core.Domain.Entities;

namespace RadarCiudadano.Core.Application.Interfaces
{
    public interface IAreaService : IBaseServices<Area, AreaDto>
    {
        Task<List<AreaDto>> GetAllQueryWithInclude();
        Task<AreaDto?> ToggleActive(int areaId, int institutionId);
        Task<List<AreaDto>> GetAllByInstitution(int? institutionId, string? searchTerm = null);
        Task<bool> HasActiveAreas(int institutionId);
    }
}
