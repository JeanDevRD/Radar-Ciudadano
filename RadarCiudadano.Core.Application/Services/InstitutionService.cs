
using AutoMapper;
using RadarCiudadano.Core.Application.DTOs.Institution;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Domain.Entities;
using RadarCiudadano.Core.Domain.Interfaces;

namespace RadarCiudadano.Core.Application.Services
{
    public class InstitutionService : BaseServices<Institution, InstitutionDto>, IInstitutionService
    {
        private new readonly IInstitutionRepository _repository;
        private new readonly IMapper _mapper;
        public InstitutionService(IInstitutionRepository repository, IMapper map) : base(map, repository)
        {
            _repository = repository;
            _mapper = map;
        }
        public async Task<List<InstitutionDto>> GetAllQueryWithInclude()
        {
            try
            {
                var entities = await GetAllQueryWithInclude(new List<string> { "Areas", "Categories", "Incidents", "Reports", "SourceConfigurations" });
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

        public async Task<InstitutionDto?> ToggleStatus(int id)
        {
            try
            {
                var entity = await _repository.GetByIdAsync(id);

                if (entity == null)
                {
                    return null;
                }
                
                if(entity.IsActive)
                {
                    entity.IsActive = false;
                }
                else
                {
                    entity.IsActive = true;
                }
                await _repository.UpdateAsync(entity, id);

                return _mapper.Map<InstitutionDto>(entity);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error in TogleStatus: {ex.Message}");
            }
        }

    }
}
