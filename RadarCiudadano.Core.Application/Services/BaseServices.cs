using AutoMapper;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Domain.Interfaces;

namespace RadarCiudadano.Core.Application.Services
{
    public class BaseServices<TEntity, TDto> : IBaseServices<TEntity, TDto>
        where TEntity : class
        where TDto : class
    {
        public readonly IMapper mapper;
        public readonly IBaseRepository<TEntity> _repository;

        public BaseServices(IMapper map, IBaseRepository<TEntity> repository)
        {
            mapper = map;
            _repository = repository;
        }

        public async Task<List<TDto>> GetAllListDto()
        {
            try
            {
                var entities = await _repository.GetAllListAsync();
                if (entities == null)
                {
                    return new List<TDto>();
                }
                return mapper.Map<List<TDto>>(entities);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error in GetAllListDto: {ex.Message}");
            }

        }

        public async Task<TDto?> GetDtoById(int id)
        {
            try
            {
                TEntity? entity = await _repository.GetByIdAsync(id);
                if (entity == null)
                {
                    return null;
                }
                TDto dto = mapper.Map<TDto>(entity);
                return dto;

            }
            catch (Exception Ex)
            {
                throw new Exception($"Error al obtener entidad por id: {Ex.Message}");
            }
        }

        public async Task<TDto?> UpdateDtoAsync(TDto dto, int id)
        {
            try
            {
                TEntity? entity = await _repository.GetByIdAsync(id);
                if (entity == null)
                {
                    return null;

                }
                else
                {
                    TEntity updateEntity = mapper.Map<TEntity>(dto);
                    entity = await _repository.UpdateAsync(updateEntity, id);
                    return mapper.Map<TDto>(entity);
                }

            }
            catch (Exception ex)
            {
                throw new Exception($"Error al modificar entidad {ex.Message}");
            }
        }

        public virtual async Task<TDto?> SaveDtoAsync(TDto dtoSave)
        {
            try
            {
                TEntity entity = mapper.Map<TEntity>(dtoSave);
                TEntity? returnEntity = await _repository.AddAsync(entity);

                if (returnEntity == null)
                {
                    return null;
                }

                return mapper.Map<TDto>(returnEntity);
            }
            catch (Exception Ex)
            {
                throw new Exception($"Error al agregar entidad{Ex.Message}");
            }
        }

        public async Task<bool> DeleteHardDtoAsync(int dtoDelete)
        {
            try
            {
                await _repository.DeleteAsync(dtoDelete);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public async Task<List<TDto>> GetWithInclude(List<string> properties)
        {
            try
            {
                var entities = await _repository.GetAllListIncluide(properties);
                if (entities == null)
                {
                    return new List<TDto>();
                }
                return mapper.Map<List<TDto>>(entities);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error in GetWithInclude: {ex.Message}");
            }
        }

        public async Task<List<TDto>> GetAllQuery()
        {
            try
            {
                var entities = _repository.GetAllQueryAsync();
                if (entities == null)
                {
                    return new List<TDto>();
                }
                return mapper.Map<List<TDto>>(entities);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error in GetAllQuery: {ex.Message}");
            }
        }

        public async Task<List<TDto>> GetAllQueryWithInclude(List<string> properties)
        {
            try
            {
                var entities = _repository.GetAllQueryIncluide(properties);
                if (entities == null)
                {
                    return new List<TDto>();
                }
                return mapper.Map<List<TDto>>(entities);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error in GetAllQueryWithInclude: {ex.Message}");
            }
        }
    }
}
