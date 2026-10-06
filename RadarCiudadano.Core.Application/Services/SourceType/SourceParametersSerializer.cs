using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Domain.Common.Enums;


using System.Text.Json;

namespace RadarCiudadano.Core.Application.Services.SourceType
{
    public class SourceParametersSerializer : ISourceParametersSerializer
    {
        private readonly ISecretProtector _protector;

        public SourceParametersSerializer(ISecretProtector protector)
        {
            _protector = protector;
        }

        // Los secretos se cifran. Si un secreto llega vacío (edición), se conserva el ya guardado.
        public string Build(ISourceTypeDefinition type, IReadOnlyDictionary<string, string?> values, string? existingJson)
        {
            var existing = ParseObject(existingJson);
            var parameters = new Dictionary<string, object?>(type.FixedParameters);

            foreach (var field in type.Fields)
            {
                var raw = values.GetValueOrDefault(field.Key)?.Trim();

                parameters[field.Key] = field.Kind switch
                {
                    FieldKind.Password => ProtectOrKeep(raw, existing, field.Key),
                    FieldKind.Number => int.TryParse(raw, out var number) ? (int?)number : null,
                    FieldKind.Checkbox => string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase),
                    FieldKind.List => SplitList(raw),
                    _ => string.IsNullOrEmpty(raw) ? null : raw
                };
            }

            return JsonSerializer.Serialize(parameters);
        }

        // Devuelve los valores para mostrar en el formulario. Los secretos nunca se devuelven.
        public Dictionary<string, string?> ReadValues(ISourceTypeDefinition type, string? json)
        {
            var values = new Dictionary<string, string?>();
            var root = ParseObject(json);

            foreach (var field in type.Fields.Where(f => f.Kind != FieldKind.Password))
            {
                values[field.Key] = root is { ValueKind: JsonValueKind.Object } r && r.TryGetProperty(field.Key, out var value)
                    ? Stringify(value)
                    : null;
            }

            return values;
        }

        private string? ProtectOrKeep(string? plain, JsonElement? existing, string key)
        {
            if (!string.IsNullOrEmpty(plain))
            {
                return _protector.Protect(plain);
            }

            return existing is { ValueKind: JsonValueKind.Object } e
                   && e.TryGetProperty(key, out var stored)
                   && stored.ValueKind == JsonValueKind.String
                ? stored.GetString()
                : null;
        }

        private static JsonElement? ParseObject(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            try
            {
                using var document = JsonDocument.Parse(json);
                return document.RootElement.Clone();
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private static string[] SplitList(string? text) =>
            (text ?? string.Empty)
                .Split([',', ';', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct()
                .ToArray();

        private static string? Stringify(JsonElement value) => value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Number => value.GetRawText(),
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            JsonValueKind.Array => string.Join(", ", value.EnumerateArray()
                .Select(item => item.GetString())
                .Where(item => !string.IsNullOrWhiteSpace(item))),
            _ => null
        };
    }
}

