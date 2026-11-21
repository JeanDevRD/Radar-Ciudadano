using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Domain.Settings
{
    public class GeminiSettings
    {
        public string ApiKey { get; set; } = string.Empty;   // solo user-secrets / variables de entorno
        public required string Model { get; set; }
        public required string BaseUrl { get; set; }
        public int TimeoutSeconds { get; set; } = 10;
    }
}
