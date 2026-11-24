using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RadarCiudadano.Core.Application.DTOs.FileStorage;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Application.Services;
using RadarCiudadano.Core.Domain.Settings;

namespace RadarCiudadano.Infrastructure.Shared.Services
{
    public class LocalFileStorageService : IFileStorageService
    {
        private readonly FileStorageSettings _settings;
        private readonly string _rootPath;
        private readonly ILogger<LocalFileStorageService> _logger;

        public LocalFileStorageService(IHostEnvironment env, IOptions<FileStorageSettings> settings, ILogger<LocalFileStorageService> logger)
        {
            _settings = settings.Value;
            _rootPath = Path.Combine(env.ContentRootPath, _settings.BasePath);
            _logger = logger;

            Directory.CreateDirectory(_rootPath);
        }

        public async Task<FileStorageResult> SaveAsync(IFormFile file, CancellationToken cancellationToken = default)
        {
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (!_settings.AllowedExtensions.Contains(extension))
            {
                return FileStorageResult.Fail("Solo se permiten archivos PDF, JPG o PNG.");
            }

            if (file.Length == 0)
            {
                return FileStorageResult.Fail("El archivo está vacío.");
            }

            if (file.Length > _settings.MaxSizeBytes)
            {
                return FileStorageResult.Fail($"El archivo no puede pasar de {_settings.MaxSizeBytes / 1024 / 1024} MB.");
            }

            var storedFileName = $"{Guid.NewGuid():N}{extension}";
            var fullPath = Path.Combine(_rootPath, storedFileName);

            await using (var fileStream = new FileStream(fullPath, FileMode.Create))
            {
                await file.CopyToAsync(fileStream, cancellationToken);
            }

            return FileStorageResult.Ok(storedFileName, Path.GetFileName(file.FileName), file.ContentType, file.Length);
        }

        public async Task<StoredFileContent?> GetAsync(string storedFileName, CancellationToken cancellationToken = default)
        {
            var fullPath = ResolvePath(storedFileName);
            if (fullPath is null || !File.Exists(fullPath))
            {
                return null;
            }

            var bytes = await File.ReadAllBytesAsync(fullPath, cancellationToken);
            return new StoredFileContent(new MemoryStream(bytes), GetContentType(Path.GetExtension(fullPath)), Path.GetFileName(fullPath));
        }

        public void Delete(string storedFileName)
        {
            var fullPath = ResolvePath(storedFileName);
            if (fullPath is null || !File.Exists(fullPath))
            {
                return;
            }

            try
            {
                File.Delete(fullPath);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "No se pudo borrar el adjunto {StoredFileName}.", storedFileName);
            }
        }

        private string? ResolvePath(string storedFileName)
        {
            if (string.IsNullOrWhiteSpace(storedFileName)
                || storedFileName.Contains('/') || storedFileName.Contains('\\') || storedFileName.Contains(".."))
            {
                return null;
            }

            return Path.Combine(_rootPath, storedFileName);
        }

        private static string GetContentType(string extension) => extension.ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            _ => "application/octet-stream"
        };
    }
}