using AutoMapper;
using RadarCiudadano.Core.Application.DTOs.Category;
using RadarCiudadano.Core.Domain.Entities;
namespace RadarCiudadano.Core.Application.Mappings.DTOs.CategoryMappers
{
    public class CategoryDtoMappingProfile : Profile
    {
        public CategoryDtoMappingProfile()
        {
            CreateMap<Category, CategoryDto>()
                .ForMember(dest => dest.Reports, opt => opt.MapFrom(src => src.Reports))
                .ReverseMap();
        }
    }
}
