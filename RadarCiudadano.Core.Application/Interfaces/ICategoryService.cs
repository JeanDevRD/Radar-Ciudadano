using RadarCiudadano.Core.Application.DTOs.Category;
using RadarCiudadano.Core.Domain.Entities;

namespace RadarCiudadano.Core.Application.Interfaces
{
    public interface ICategoryService : IBaseServices<Category, CategoryDto>
    {
        public Task<List<CategoryDto>> GetAllQueryWithInclude();
    }
}
