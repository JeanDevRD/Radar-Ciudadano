using AutoMapper;
using RadarCiudadano.Core.Application.DTOs.SourceConfiguration;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Domain.Entities;
using RadarCiudadano.Core.Domain.Interfaces;

namespace RadarCiudadano.Core.Application.Services
{
    public class SourceConfigurationService : BaseServices<SourceConfiguration, SourceConfigurationDto>, ISourceConfigurationService
    {
        private readonly IInstitutionRepository _institutions;
        private readonly ISourceTypeCatalog _catalog;
        private readonly ISourceParametersSerializer _serializer;
        private readonly ISourceInputValidator _validator;
        private readonly IEnumerable<ISourceConnectionTester> _testers;
        private readonly IMapper _mapper;

        public SourceConfigurationService(
            ISourceConfigurationRepository repository,
            IMapper map,
            IInstitutionRepository institutions,
            ISourceTypeCatalog catalog,
            ISourceParametersSerializer serializer,
            ISourceInputValidator validator,
            IMapper mapper,
            IEnumerable<ISourceConnectionTester> testers) : base(map, repository)
           
        {
            _institutions = institutions;
            _catalog = catalog;
            _serializer = serializer;
            _validator = validator;
            _testers = testers;
            _mapper = mapper;
        }

        public async Task<List<SourceConfigurationDto>> GetAllQueryWithInclude()
        {
            try
            {
                var entities = await GetAllQueryWithInclude(new List<string> { "Institution" });
                return entities ?? new List<SourceConfigurationDto>();
            }
            catch (Exception ex)
            {
                throw new Exception($"Error in GetAllQueryWithInclude: {ex.Message}", ex);
            }
        }

        // institutionId null = todas las instituciones (MAP).
        public Task<List<SourceConfigurationDto>> GetFiltered(int? institutionId, string? searchTerm = null, string? sourceType = null)
        {
            try
            {
                var query = _repository.GetAllQueryIncluide(["Institution"]);

                if (institutionId.HasValue)
                {
                    query = query.Where(s => s!.InstitutionId == institutionId.Value);
                }

                if (!string.IsNullOrWhiteSpace(sourceType))
                {
                    query = query.Where(s => s!.SourceType == sourceType);
                }

                if (!string.IsNullOrWhiteSpace(searchTerm))
                {
                    var term = searchTerm.Trim().ToLower();
                    query = query.Where(s => s!.Name.ToLower().Contains(term));
                }

                var entities = query
                    .OrderBy(s => s!.Institution!.Name)
                    .ThenBy(s => s!.Name)
                    .ToList();

                return Task.FromResult(mapper.Map<List<SourceConfigurationDto>>(entities));
            }
            catch (Exception ex)
            {
                throw new Exception($"Error in GetFiltered: {ex.Message}", ex);
            }
        }

        public async Task<SaveSourceConfigurationDto?> GetForEditAsync(int id, int? scopeInstitutionId)
        {
            var source = await GetInScopeAsync(id, scopeInstitutionId);
            if (source is null)
            {
                return null;
            }

            var type = _catalog.Find(source.SourceType);

            return new SaveSourceConfigurationDto
            {
                Id = source.Id,
                InstitutionId = source.InstitutionId,
                Name = source.Name,
                SourceType = source.SourceType,
                ExtractionFrequencyMinutes = source.ExtractionFrequencyMinutes,
                IsActive = source.IsActive,
                Values = type is null ? new() : _serializer.ReadValues(type, source.ParametersJson)
            };
        }

        public async Task<SaveSourceConfigurationResultDto> CreateAsync(SaveSourceConfigurationDto input)
        {
            var result = new SaveSourceConfigurationResultDto();

            var type = _catalog.Find(input.SourceType);
            if (type is null)
            {
                result.Errors.Add(new FieldErrorDto(nameof(input.SourceType), "El tipo de fuente no es válido."));
                return result;
            }

            var institution = await _institutions.GetByIdAsync(input.InstitutionId);
            if (institution is null || !institution.IsActive)
            {
                result.Errors.Add(new FieldErrorDto(nameof(input.InstitutionId), "Selecciona una institución activa."));
            }

            result.Errors.AddRange(ValidateCommon(input, type, isNew: true));

            if (result.Errors.Count > 0)
            {
                return result;
            }

            var dto = new SourceConfigurationDto
            {
                Id = 0,
                InstitutionId = input.InstitutionId,
                Name = input.Name.Trim(),
                SourceType = type.Type,
                ExtractionFrequencyMinutes = input.ExtractionFrequencyMinutes,
                ParametersJson = _serializer.Build(type, input.Values, existingJson: null),
                IsActive = input.IsActive
            };

            result.Source = await SaveDtoAsync(dto);

            if (result.Source is null)
            {
                result.Errors.Add(new FieldErrorDto(string.Empty, "Ocurrió un error al guardar la fuente."));
            }

            return result;
        }

        public async Task<SaveSourceConfigurationResultDto> UpdateAsync(SaveSourceConfigurationDto input, int? scopeInstitutionId)
        {
            var result = new SaveSourceConfigurationResultDto();

            var current = await GetInScopeAsync(input.Id, scopeInstitutionId);
            if (current is null)
            {
                result.NotFound = true;
                return result;
            }

            // El tipo y la institución no se editan: se toman de lo guardado.
            var type = _catalog.Find(current.SourceType);
            if (type is null)
            {
                result.Errors.Add(new FieldErrorDto(string.Empty, "El tipo de esta fuente ya no está disponible."));
                return result;
            }

            result.Errors.AddRange(ValidateCommon(input, type, isNew: false));

            if (result.Errors.Count > 0)
            {
                return result;
            }

            // El estado y la última ejecución no se tocan aquí.
            var dto = new SourceConfigurationDto
            {
                Id = current.Id,
                InstitutionId = current.InstitutionId,
                Name = input.Name.Trim(),
                SourceType = current.SourceType,
                ExtractionFrequencyMinutes = input.ExtractionFrequencyMinutes,
                ParametersJson = _serializer.Build(type, input.Values, current.ParametersJson),
                LastExecution = current.LastExecution,
                IsActive = current.IsActive
            };

            result.Source = await UpdateDtoAsync(dto, current.Id);

            if (result.Source is null)
            {
                result.Errors.Add(new FieldErrorDto(string.Empty, "Ocurrió un error al guardar la fuente."));
            }

            return result;
        }

        public async Task<SourceConfigurationDto?> ToggleActive(int id, int? scopeInstitutionId)
        {
            try
            {
                var source = await _repository.GetByIdAsync(id);

                if (source == null || (scopeInstitutionId.HasValue && source.InstitutionId != scopeInstitutionId.Value))
                {
                    return null;
                }

                source.IsActive = !source.IsActive;
                await _repository.UpdateAsync(source, id);
                return _mapper.Map<SourceConfigurationDto>(source);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error in ToggleActive: {ex.Message}", ex);
            }
        }

        // Prueba las credenciales del formulario sin guardar nada. Usa el mismo JSON que leerán los jobs.
        public async Task<SourceTestResultDto> TestConnectionAsync(SaveSourceConfigurationDto input, int? scopeInstitutionId, CancellationToken cancellationToken = default)
        {
            var sourceType = input.SourceType;
            string? existingJson = null;
            var isNew = input.Id == 0;

            if (!isNew)
            {
                var current = await GetInScopeAsync(input.Id, scopeInstitutionId);
                if (current is null)
                {
                    return new SourceTestResultDto(false, "La fuente no existe.");
                }

                sourceType = current.SourceType;
                existingJson = current.ParametersJson;
            }

            var type = _catalog.Find(sourceType);
            var tester = _testers.FirstOrDefault(t => string.Equals(t.Type, sourceType, StringComparison.OrdinalIgnoreCase));

            if (type is null || tester is null)
            {
                return new SourceTestResultDto(false, "Este tipo de fuente no tiene prueba de conexión.");
            }

            if (_validator.ValidateParameters(type, input.Values, isNew).Count > 0)
            {
                return new SourceTestResultDto(false, "Completa los campos de conexión antes de probar.");
            }

            var json = _serializer.Build(type, input.Values, existingJson);
            return await tester.TestAsync(json, cancellationToken);
        }

        // Reglas comunes de crear y editar.
        private List<FieldErrorDto> ValidateCommon(SaveSourceConfigurationDto input, ISourceTypeDefinition type, bool isNew)
        {
            var errors = new List<FieldErrorDto>();

            if (string.IsNullOrWhiteSpace(input.Name))
            {
                errors.Add(new FieldErrorDto(nameof(input.Name), "Ingresa el nombre de la fuente."));
            }

            errors.AddRange(_validator.ValidateFrequency(type, input.ExtractionFrequencyMinutes));
            errors.AddRange(_validator.ValidateParameters(type, input.Values, isNew));

            return errors;
        }

        // Una fuente de otra institución se trata como inexistente (RN-07).
        private async Task<SourceConfigurationDto?> GetInScopeAsync(int id, int? scopeInstitutionId)
        {
            var source = await GetDtoById(id);

            return source is null || (scopeInstitutionId.HasValue && source.InstitutionId != scopeInstitutionId.Value)
                ? null
                : source;
        }
    }
}