using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Domain.Settings
{
    public class GeminiSettings
    {
        public string ApiKey { get; set; } = string.Empty;   // solo user-secrets / variables de entorno
        public string? FallbackApiKey { get; set; }          // admite una clave o varias separadas por coma
        public List<string> FallbackApiKeys { get; set; } = [];
        public required string Model { get; set; }
        public required string BaseUrl { get; set; }
        public int TimeoutSeconds { get; set; } = 10;

        public IReadOnlyList<string> GetConfiguredApiKeys()
        {
            var keys = new List<string>();
            void AddKeys(string? raw)
            {
                if (string.IsNullOrWhiteSpace(raw)) return;
                foreach (var part in raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    if (!string.IsNullOrWhiteSpace(part) && !keys.Contains(part, StringComparer.Ordinal))
                    {
                        keys.Add(part);
                    }
                }
            }

            AddKeys(ApiKey);
            AddKeys(FallbackApiKey);

            foreach (var extra in FallbackApiKeys)
            {
                AddKeys(extra);
            }

            return keys;
        }
    }
}
