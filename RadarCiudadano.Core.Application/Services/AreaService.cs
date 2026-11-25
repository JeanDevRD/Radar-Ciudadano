using AutoMapper;
using RadarCiudadano.Core.Application.DTOs.Area;
using RadarCiudadano.Core.Application.DTOs.Category;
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

        public async Task<List<AreaDto>> GetAllByInstitution(int? institutionId, string? searchTerm = null)
        {
            try
            {
                var list = await _repository.GetAllListAsync();

                var entities = list.Where(c => c.InstitutionId == institutionId);

                if (!string.IsNullOrWhiteSpace(searchTerm))
                {
                    var term = searchTerm.Trim();
                    entities = entities.Where(c => c.Name.Contains(term, StringComparison.OrdinalIgnoreCase));
                }

                return mapper.Map<List<AreaDto>>(entities.OrderBy(c => c.Name).ToList());
            }
            catch (Exception ex)
            {
                throw new Exception($"Error in GetAllByInstitution: {ex.Message}", ex);
            }
        }

        // Para el aviso de RN-09: la IA no tendría con qué clasificar.
        public async Task<bool> HasActiveAreas(int institutionId)
        {
            try
            {
                var list = await _repository.GetAllListAsync();
                return list.Any(c => c.InstitutionId == institutionId && c.IsActive);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error in HasActiveAreas: {ex.Message}", ex);
            }
        }

        public async Task<AreaDto?> ToggleActive(int areaId, int institutionId)
        {
            try
            {
                var areas = await _repository.GetByIdAsync(areaId);

                // Solo puede cambiar categorías de su propia institución (RN-07).
                if (areas == null || areas.InstitutionId != institutionId)
                {
                    return null;
                }

                areas.IsActive = !areas.IsActive;
                await _repository.UpdateAsync(areas, areaId);
                return mapper.Map<AreaDto>(areas);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error in ToggleActive: {ex.Message}", ex);
            }
        }
    }
}
