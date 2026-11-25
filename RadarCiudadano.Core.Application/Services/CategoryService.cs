using AutoMapper;
using RadarCiudadano.Core.Application.DTOs.Category;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Domain.Entities;
using RadarCiudadano.Core.Domain.Interfaces;

namespace RadarCiudadano.Core.Application.Services
{
    public class CategoryService : BaseServices<Category, CategoryDto>, ICategoryService
    {
        public CategoryService(ICategoryRepository repository, IMapper map) : base(map, repository)
        {
        }

        public async Task<List<CategoryDto>> GetAllQueryWithInclude()
        {
            try
            {
                var entities = await GetAllQueryWithInclude(new List<string> { "Reports", "Institution" });
                return entities ?? new List<CategoryDto>();
            }
            catch (Exception ex)
            {
                throw new Exception($"Error in GetAllQueryWithInclude: {ex.Message}", ex);
            }
        }

        public async Task<List<CategoryDto>> GetAllByInstitution(int? institutionId, string? searchTerm = null)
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

                return mapper.Map<List<CategoryDto>>(entities.OrderBy(c => c.Name).ToList());
            }
            catch (Exception ex)
            {
                throw new Exception($"Error in GetAllByInstitution: {ex.Message}", ex);
            }
        }

        // Para el aviso de RN-09: la IA no tendría con qué clasificar.
        public async Task<bool> HasActiveCategories(int institutionId)
        {
            try
            {
                var list = await _repository.GetAllListAsync();
                return list.Any(c => c.InstitutionId == institutionId && c.IsActive);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error in HasActiveCategories: {ex.Message}", ex);
            }
        }

        public async Task<CategoryDto?> ToggleActive(int categoryId, int institutionId)
        {
            try
            {
                var category = await _repository.GetByIdAsync(categoryId);

                // Solo puede cambiar categorías de su propia institución (RN-07).
                if (category == null || category.InstitutionId != institutionId)
                {
                    return null;
                }

                category.IsActive = !category.IsActive;
                var result = await _repository.UpdateAsync(category, categoryId);
                return mapper.Map<CategoryDto>(result);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error in ToggleActive: {ex.Message}", ex);
            }
        }
    }
}