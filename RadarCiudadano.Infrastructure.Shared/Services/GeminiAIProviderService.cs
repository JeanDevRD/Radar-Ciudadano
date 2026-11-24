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
            if (string.IsNullOrWhiteSpace(_settings.ApiKey))
            {
                throw new InvalidOperationException("La API key de Gemini no está configurada (AiSettings:ApiKey).");
            }

            var requestUrl = $"{_settings.BaseUrl.TrimEnd('/')}/{_settings.Model}:generateContent";

            var requestBody = new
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
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, requestUrl)
            {
                Content = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json")
            };
         
            request.Headers.Add("x-goog-api-key", _settings.ApiKey);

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
                throw new TimeoutException($"Gemini no respondió en {_settings.TimeoutSeconds} segundos.");
            }

            using (response)
            {
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError("Gemini API respondió con error {StatusCode}: {Body}", response.StatusCode, responseText);
                    throw new InvalidOperationException($"Error al invocar Gemini API: {response.StatusCode}");
                }
            }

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