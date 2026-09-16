using RadarCiudadano.Core.Application.DTOs.SourceConfiguration;
using RadarCiudadano.Core.Domain.Entities;

namespace RadarCiudadano.Core.Application.Interfaces
{
    public interface ISourceConfigurationService : IBaseServices<SourceConfiguration, SourceConfigurationDto>
    {
        public Task<List<SourceConfigurationDto>> GetAllQueryWithInclude();
    }
}
