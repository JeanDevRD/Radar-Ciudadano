using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Domain.Settings
{
    public class GeminiSettings
    {
        public string ApiKey { get; set; } = string.Empty;   // solo user-secrets / variables de entorno
        public List<string> FallbackApiKeys { get; set; } = [];
        public required string Model { get; set; }
        public required string BaseUrl { get; set; }
        public int TimeoutSeconds { get; set; } = 10;

        public IReadOnlyList<string> GetConfiguredApiKeys()
        {
            var keys = new List<string>();
            if (!string.IsNullOrWhiteSpace(ApiKey))
            {
                keys.Add(ApiKey.Trim());
            }

            foreach (var extra in FallbackApiKeys)
            {
                if (!string.IsNullOrWhiteSpace(extra) && !keys.Contains(extra.Trim(), StringComparer.Ordinal))
                {
                    keys.Add(extra.Trim());
                }
            }

            return keys;
        }
    }
}
