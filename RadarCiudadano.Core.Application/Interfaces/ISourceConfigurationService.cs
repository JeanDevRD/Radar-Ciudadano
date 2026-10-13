using RadarCiudadano.Core.Application.DTOs.SourceConfiguration;
using RadarCiudadano.Core.Domain.Entities;

namespace RadarCiudadano.Core.Application.Interfaces
{
    public interface ISourceConfigurationService : IBaseServices<SourceConfiguration, SourceConfigurationDto>
    {
        Task<List<SourceConfigurationDto>> GetAllQueryWithInclude();
        Task<List<SourceConfigurationDto>> GetFiltered(int? institutionId, string? searchTerm = null, string? sourceType = null);

        Task<SaveSourceConfigurationDto?> GetForEditAsync(int id, int? scopeInstitutionId);
        Task<SaveSourceConfigurationResultDto> CreateAsync(SaveSourceConfigurationDto input);
        Task<SaveSourceConfigurationResultDto> UpdateAsync(SaveSourceConfigurationDto input, int? scopeInstitutionId);
        Task<SourceConfigurationDto?> ToggleActive(int id, int? scopeInstitutionId);

        Task<SourceTestResultDto> TestConnectionAsync(SaveSourceConfigurationDto input, int? scopeInstitutionId, CancellationToken cancellationToken = default);
    }
}
