using Microsoft.Extensions.Logging;
using RadarCiudadano.Core.Application.DTOs.SourceConfiguration;
using RadarCiudadano.Core.Application.Interfaces;
using System.Text.Json;

namespace RadarCiudadano.Core.Application.Services
{
    public abstract class ConnectionTesterBase : ISourceConnectionTester
    {
        public const string HttpClientName = "SourceConnectionTesters";

        private readonly ISecretProtector _protector;
        private readonly ILogger _logger;

        protected ConnectionTesterBase(ISecretProtector protector, ILogger logger)
        {
            _protector = protector;
            _logger = logger;
        }

        public abstract string Type { get; }

        protected abstract Task<SourceTestResultDto> ExecuteAsync(JsonElement parameters, CancellationToken ct);

        public async Task<SourceTestResultDto> TestAsync(string parametersJson, CancellationToken ct = default)
        {
            try
            {
                using var document = JsonDocument.Parse(parametersJson);
                return await ExecuteAsync(document.RootElement, ct);
            }
            catch (System.Security.Cryptography.CryptographicException)
            {
                return Fail("No se pudo descifrar una credencial guardada. Vuelve a escribirla.");
            }
            catch (OperationCanceledException)
            {
                return Fail("La conexión tardó demasiado.");
            }
            catch (HttpRequestException)
            {
                return Fail("No se pudo alcanzar el servidor. Revisa la dirección.");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Falló la prueba de conexión de una fuente {SourceType}", Type);
                return Fail("No se pudo conectar. Revisa los datos ingresados.");
            }
        }

        protected string? Secret(JsonElement p, string key)
        {
            var stored = Str(p, key);
            return string.IsNullOrEmpty(stored) ? null : _protector.Unprotect(stored);
        }

        protected static string? Str(JsonElement p, string key) =>
            p.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

        protected static int? Int(JsonElement p, string key) =>
            p.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var n) ? n : null;

        protected static bool? Bool(JsonElement p, string key) =>
            p.TryGetProperty(key, out var v) && v.ValueKind is JsonValueKind.True or JsonValueKind.False ? v.GetBoolean() : null;

        protected static SourceTestResultDto Ok(string message) => new(true, message);

        protected static SourceTestResultDto Fail(string message) => new(false, message);
    }
}
