
using AutoMapper;
using RadarCiudadano.Core.Application.DTOs.Institution;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Domain.Entities;
using RadarCiudadano.Core.Domain.Interfaces;

namespace RadarCiudadano.Core.Application.Services
{
    public class InstitutionService : BaseServices<Institution, InstitutionDto>, IInstitutionService
    {
        public InstitutionService(IInstitutionRepository repository, IMapper map) : base(map, repository)
        {
        }
        public async Task<List<InstitutionDto>> GetAllQueryWithInclude()
        {
            try
            {
                var entities = await GetAllQueryWithInclude(new List<string> { "Areas", "Categories", "Incidents","Reports", "SourceConfigurations" });
                if (entities == null)
                {
                    return new List<InstitutionDto>();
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
