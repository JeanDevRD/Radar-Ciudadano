using RadarCiudadano.Core.Application.Interfaces;
using System.Text.Json;

namespace RadarCiudadano.Core.Application.Services.Ingestion
{
    // Lectura tipada de SourceConfiguration.ParametersJson. Las claves son las de cada SourceTypeDefinition.
    public sealed class SourceParameters
    {
        private readonly JsonElement _root;
        private readonly ISecretProtector _protector;

        private SourceParameters(JsonElement root, ISecretProtector protector)
        {
            _root = root;
            _protector = protector;
        }

        public static SourceParameters Parse(string? json, ISecretProtector protector)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new InvalidOperationException("La fuente no tiene parámetros guardados.");
            }

            using var document = JsonDocument.Parse(json);

            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidOperationException("Los parámetros de la fuente no son válidos.");
            }

            return new SourceParameters(document.RootElement.Clone(), protector);
        }

        public string? Str(string key) =>
            _root.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

        public int? Int(string key) =>
            _root.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var n) ? n : null;

        public bool? Bool(string key) =>
            _root.TryGetProperty(key, out var v) && v.ValueKind is JsonValueKind.True or JsonValueKind.False ? v.GetBoolean() : null;

        public IReadOnlyList<string> List(string key)
        {
            if (!_root.TryGetProperty(key, out var v) || v.ValueKind != JsonValueKind.Array)
            {
                return [];
            }

            return v.EnumerateArray()
                .Where(i => i.ValueKind == JsonValueKind.String)
                .Select(i => i.GetString()!)
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .ToList();
        }

        // Descifra con DataProtection. Lanza CryptographicException si las llaves cambiaron.
        public string? Secret(string key)
        {
            var stored = Str(key);
            return string.IsNullOrEmpty(stored) ? null : _protector.Unprotect(stored);
        }
    }
}
