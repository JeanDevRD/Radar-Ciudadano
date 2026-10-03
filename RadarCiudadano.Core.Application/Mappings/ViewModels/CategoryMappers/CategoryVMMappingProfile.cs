using AutoMapper;
using RadarCiudadano.Core.Application.DTOs.Category;
using RadarCiudadano.Core.Application.ViewModels.Category;
namespace RadarCiudadano.Core.Application.Mappings.ViewModels.CategoryMappers
{
    public class CategoryVMMappingProfile : Profile
    {
        public CategoryVMMappingProfile() 
        {
            CreateMap<CategoryDto, CategoryViewModel>()
                .ReverseMap();
        }
    }
}
