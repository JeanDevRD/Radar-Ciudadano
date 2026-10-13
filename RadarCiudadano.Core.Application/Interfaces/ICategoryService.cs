using RadarCiudadano.Core.Application.DTOs.Category;
using RadarCiudadano.Core.Domain.Entities;

namespace RadarCiudadano.Core.Application.Interfaces
{
    public interface ICategoryService : IBaseServices<Category, CategoryDto>
    {
        Task<List<CategoryDto>> GetAllQueryWithInclude();
        Task<List<CategoryDto>> GetAllByInstitution(int? institutionId, string? searchTerm = null);
        Task<bool> HasActiveCategories(int institutionId);
        Task<CategoryDto?> ToggleActive(int categoryId, int institutionId);
    }
}
