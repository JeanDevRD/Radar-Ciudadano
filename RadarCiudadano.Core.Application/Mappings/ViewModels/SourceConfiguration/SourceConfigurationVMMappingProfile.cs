using AutoMapper;
using RadarCiudadano.Core.Application.DTOs.SourceConfiguration;
using RadarCiudadano.Core.Application.ViewModels.SourceConfiguration;
namespace RadarCiudadano.Core.Application.Mappings.ViewModels.SourceConfiguration
{
    public class SourceConfigurationVMMappingProfile : Profile
    {
        public SourceConfigurationVMMappingProfile()
        {
            CreateMap<SourceConfigurationDto, SourceConfigurationViewModel>();

            CreateMap<SaveSourceConfigurationViewModel, SaveSourceConfigurationDto>()
                .ReverseMap();
        }
    }
}
