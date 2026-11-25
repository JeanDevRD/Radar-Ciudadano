using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Domain.Settings
{
    public class FileStorageSettings
    {
        public string BasePath { get; set; } = "Storage/Reports";
        public long MaxSizeBytes { get; set; } = 5 * 1024 * 1024;   
        public string[] AllowedExtensions { get; set; } = [".pdf", ".jpg", ".jpeg", ".png"];
    }
}
