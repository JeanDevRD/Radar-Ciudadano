using AutoMapper;
using RadarCiudadano.Core.Application.DTOs.Area;
using RadarCiudadano.Core.Application.ViewModels.Area;
namespace RadarCiudadano.Core.Application.Mappings.ViewModels.AreaMappers
{
    public class AreaVMMappingProfile : Profile
    {
        public AreaVMMappingProfile()
        {
            CreateMap<AreaViewModel, AreaDto>()
                .ReverseMap();
        }
    }
}
