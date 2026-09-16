using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.Interfaces
{
    public interface IBaseServices<TEntity,TDto>
    {
        Task<List<TDto>> GetAllListDto();
        Task<TDto?> GetDtoById(int id);
        Task<TDto?> UpdateDtoAsync(TDto dtoUpdate, int id);
        Task<TDto?> SaveDtoAsync(TDto dtoSave);
        Task<List<TDto>> GetWithInclude(List<string> properties);
        Task<bool> DeleteHardDtoAsync(int dtoDelete);
        Task<List<TDto>> GetAllQuery();
        Task<List<TDto>> GetAllQueryWithInclude(List<string> properties);
    }
}
