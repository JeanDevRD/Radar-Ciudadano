using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.DTOs.FileStorage
{
    public record FileStorageResult(bool Success, string? Error, string? StoredFileName, string? OriginalFileName, string? ContentType, long? SizeBytes)
    {
        public static FileStorageResult Fail(string error) => new(false, error, null, null, null, null);

        public static FileStorageResult Ok(string storedFileName, string originalFileName, string contentType, long sizeBytes) =>
            new(true, null, storedFileName, originalFileName, contentType, sizeBytes);
    }
}
