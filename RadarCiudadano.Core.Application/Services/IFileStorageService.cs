using Microsoft.AspNetCore.Http;
using RadarCiudadano.Core.Application.DTOs.FileStorage;

namespace RadarCiudadano.Core.Application.Services
{
    public interface IFileStorageService
    {
        Task<FileStorageResult> SaveAsync(IFormFile file, CancellationToken cancellationToken = default);
        Task<StoredFileContent?> GetAsync(string storedFileName, CancellationToken cancellationToken = default);
        void Delete(string storedFileName);
    }
}
