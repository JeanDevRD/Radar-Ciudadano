using AutoMapper;
using RadarCiudadano.Core.Application.DTOs.Category;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Domain.Entities;
using RadarCiudadano.Core.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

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
                var entities = await GetAllQueryWithInclude(new List<string> {"Reports", "Institution"});
                if (entities == null)
                {
                    return new List<CategoryDto>();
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
