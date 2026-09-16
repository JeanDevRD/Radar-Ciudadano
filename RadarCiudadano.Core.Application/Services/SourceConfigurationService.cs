using AutoMapper;
using RadarCiudadano.Core.Application.DTOs.SourceConfiguration;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Domain.Entities;
using RadarCiudadano.Core.Domain.Interfaces;

namespace RadarCiudadano.Core.Application.Services
{
    public class SourceConfigurationService : BaseServices<SourceConfiguration, SourceConfigurationDto>, ISourceConfigurationService
    {
        public SourceConfigurationService(ISourceConfigurationRepository repository, IMapper map) : base(map, repository)
        {
          
        }

        public async Task<List<SourceConfigurationDto>> GetAllQueryWithInclude()
        {
            try
            {
                var entities = await GetAllQueryWithInclude(new List<string> { "Institution" });
                if (entities == null)
                {
                    return new List<SourceConfigurationDto>();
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
