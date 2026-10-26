using AutoMapper;
using RadarCiudadano.Core.Application.DTOs.Incident;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Domain.Common.Enums;
using RadarCiudadano.Core.Domain.Interfaces;

namespace RadarCiudadano.Core.Application.Services
{
    // TODO: coordinar con la Persona 2 (dueña del Módulo 10 / IIncidentWorkflowService)
    // antes de que ella implemente su parte, para no duplicar lógica.
    public class IncidentQuery : IIncidentQuery
    {
        private readonly IIncidentRepository _repository;
        private readonly IMapper _mapper;

        public IncidentQuery(IIncidentRepository repository, IMapper mapper)
        {
            _repository = repository;
            _mapper = mapper;
        }

        public async Task<List<IncidentDto>> GetOpenByInstitutionAsync(int institutionId)
        {
            try
            {
                var all = await _repository.GetAllListAsync();

                var open = all
                    .Where(i => i.InstitutionId == institutionId
                                && (i.Status == IncidentStatus.Open.ToString()
                                    || i.Status == IncidentStatus.Monitoring.ToString()))
                    .OrderByDescending(i => i.OpeningDate)
                    .ToList();

                return _mapper.Map<List<IncidentDto>>(open);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error in GetOpenByInstitutionAsync: {ex.Message}", ex);
            }
        }
    }
}