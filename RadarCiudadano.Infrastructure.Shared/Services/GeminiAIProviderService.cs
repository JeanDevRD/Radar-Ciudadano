using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Domain.Settings;
using System.Text;
using System.Text.Json;

namespace RadarCiudadano.Infrastructure.Shared.Services
{
    public class GeminiAIProviderService : IAiProviderService
    {
        private readonly HttpClient _httpClient;
        private readonly GeminiSettings _settings;
        private readonly ILogger<GeminiAIProviderService> _logger;

        public GeminiAIProviderService(HttpClient httpClient, IOptions<GeminiSettings> settings, ILogger<GeminiAIProviderService> logger)
        {
            _httpClient = httpClient;
            _settings = settings.Value;
            _logger = logger;
        }

        public string ModelName => _settings.Model;

        public async Task<string> GenerateContentAsync(string prompt, bool jsonResponse = false, CancellationToken cancellationToken = default)
        {
            var apiKeys = _settings.GetConfiguredApiKeys();
            if (apiKeys.Count == 0)
            {
                throw new InvalidOperationException("La API key de Gemini no está configurada (AiSettings:ApiKey).");
            }

            var requestUrl = $"{_settings.BaseUrl.TrimEnd('/')}/{_settings.Model}:generateContent";
            var payload = JsonSerializer.Serialize(new
            {
                contents = new[]
                {
                    new { role = "user", parts = new[] { new { text = prompt } } }
                },
                generationConfig = new
                {
                    responseMimeType = jsonResponse ? "application/json" : "text/plain",
                    temperature = 0.2,
                    thinkingConfig = new { thinkingBudget = 0 }
                }
            });

            Exception? lastError = null;

            for (var i = 0; i < apiKeys.Count; i++)
            {
                var apiKey = apiKeys[i];
                var hasNext = i < apiKeys.Count - 1;

                using var request = new HttpRequestMessage(HttpMethod.Post, requestUrl)
                {
                    Content = new StringContent(payload, Encoding.UTF8, "application/json")
                };
                request.Headers.Add("x-goog-api-key", apiKey);

                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeout.CancelAfter(TimeSpan.FromSeconds(_settings.TimeoutSeconds));

                string responseText;
                HttpResponseMessage response;
                try
                {
                    response = await _httpClient.SendAsync(request, timeout.Token);
                    responseText = await response.Content.ReadAsStringAsync(timeout.Token);
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    lastError = new TimeoutException($"Gemini no respondió en {_settings.TimeoutSeconds} segundos.");
                    if (hasNext)
                    {
                        _logger.LogWarning("Gemini API key #{Index} excedió el timeout; probando siguiente clave.", i + 1);
                        continue;
                    }
                    throw lastError;
                }

                using (response)
                {
                    if (!response.IsSuccessStatusCode)
                    {
                        _logger.LogError("Gemini API (key #{Index}) respondió con error {StatusCode}: {Body}", i + 1, response.StatusCode, responseText);
                        lastError = new InvalidOperationException($"Error al invocar Gemini API: {response.StatusCode}");
                        if (hasNext)
                        {
                            _logger.LogWarning("Probando siguiente API key de respaldo de Gemini (#{NextIndex}).", i + 2);
                            continue;
                        }
                        _logger.LogWarning("No hay más API keys de respaldo de Gemini configuradas (total cargadas: {Count}).", apiKeys.Count);
                        throw lastError;
                    }
                }

                return ExtractResponseText(responseText);
            }

            throw lastError ?? new InvalidOperationException("No se pudo obtener respuesta de Gemini.");
        }

        private static string ExtractResponseText(string responseText)
        {
            using var doc = JsonDocument.Parse(responseText);

            if (!doc.RootElement.TryGetProperty("candidates", out var candidates) || candidates.GetArrayLength() == 0)
            {
                throw new InvalidOperationException("Gemini no devolvió ningún resultado (posible bloqueo de contenido).");
            }

            var candidate = candidates[0];

            if (!candidate.TryGetProperty("content", out var contentEl)
                || !contentEl.TryGetProperty("parts", out var parts)
                || parts.GetArrayLength() == 0)
            {
                var reason = candidate.TryGetProperty("finishReason", out var fr) ? fr.GetString() : "desconocido";
                throw new InvalidOperationException($"Gemini devolvió una respuesta vacía (finishReason: {reason}).");
            }

            return parts[0].GetProperty("text").GetString() ?? string.Empty;
        }
    }
}