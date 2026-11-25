using RadarCiudadano.Core.Application.DTOs.Institution;
using RadarCiudadano.Core.Domain.Entities;

namespace RadarCiudadano.Core.Application.Interfaces
{
    public interface IInstitutionService : IBaseServices<Institution, InstitutionDto>
    {
        public Task<List<InstitutionDto>> GetAllQueryWithInclude();
        public Task<InstitutionDto?> ToggleStatus(int id);
    }
}
