using Microsoft.Extensions.Logging;
using RadarCiudadano.Core.Application.DTOs.Ai;
using RadarCiudadano.Core.Application.Helpers;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Domain.Common.Enums;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RadarCiudadano.Core.Application.Services
{
    public class AiClassifier : IAiClassifier
    {
        private const int MaxSummaryLength = 1000;   // Report.AiSummary
        private const int MaxKeywordsLength = 500;   // Report.Keywords

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            NumberHandling = JsonNumberHandling.AllowReadingFromString
        };

        private readonly IAiProviderService _ai;
        private readonly IPromptBuilder _promptBuilder;
        private readonly ILogger<AiClassifier> _logger;

        public AiClassifier(IAiProviderService ai, IPromptBuilder promptBuilder, ILogger<AiClassifier> logger)
        {
            _ai = ai;
            _promptBuilder = promptBuilder;
            _logger = logger;
        }

        public async Task<AiClassificationResult> ClassifyAsync(AiClassificationRequest request, CancellationToken cancellationToken = default)
        {
            // 1. Llamada a la IA. Cualquier fallo (timeout, cuota, bloqueo) se devuelve como Fail:
            //    el intake deja el reporte en PendingClassification y el job lo reintenta.
            string raw;
            try
            {
                var prompt = _promptBuilder.Build(request);
                raw = await _ai.GenerateContentAsync(prompt, jsonResponse: true, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Falló la llamada a la IA al clasificar un reporte.");
                return AiClassificationResult.Fail(ex.Message);
            }

            // 2. Parseo.
            GeminiClassification? parsed;
            try
            {
                parsed = JsonSerializer.Deserialize<GeminiClassification>(ExtractJson(raw), JsonOptions);
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "La IA devolvió un JSON que no se pudo leer.");
                return AiClassificationResult.Fail("La IA devolvió una respuesta que no es JSON válido.");
            }

            if (parsed is null)
            {
                return AiClassificationResult.Fail("La IA devolvió una respuesta vacía.");
            }

            // 3. Validación contra el catálogo real (RN-09): lo que no esté en las listas queda en null.
            var category = request.Categories.FirstOrDefault(c => Same(c.Name, parsed.Category));
            if (!string.IsNullOrWhiteSpace(parsed.Category) && category is null)
            {
                _logger.LogWarning("La IA devolvió una categoría que no está entre las activas: {Category}", parsed.Category);
            }

            var area = request.Areas.FirstOrDefault(a => Same(a.Name, parsed.Area));

            var incident = parsed.RelatedIncidentId is int incidentId
                ? request.OpenIncidents.FirstOrDefault(i => i.Id == incidentId)
                : null;

            Sentiment? sentiment = AiVocabulary.Sentiments.TryGetValue(parsed.Sentiment?.Trim() ?? string.Empty, out var s) ? s : null;
            Priority? priority = AiVocabulary.Priorities.TryGetValue(parsed.Priority?.Trim() ?? string.Empty, out var p) ? p : null;

            var summary = string.IsNullOrWhiteSpace(parsed.Summary) ? null : Cut(parsed.Summary.Trim(), MaxSummaryLength);
            var keywords = NormalizeKeywords(parsed.Keywords);

            // Un JSON sin nada útil cuenta como fallo: se reintenta en vez de guardar un reporte "clasificado" vacío.
            if (summary is null && sentiment is null && priority is null)
            {
                return AiClassificationResult.Fail("La IA no devolvió datos utilizables.");
            }

            return new AiClassificationResult
            {
                Success = true,
                CategoryId = category?.Id,
                AreaId = area?.Id,
                Sentiment = sentiment,
                Priority = priority,
                Summary = summary,
                Keywords = keywords,
                SuggestedIncidentId = incident?.Id,
                ModelUsed = _ai.ModelName
            };
        }

        // Quita los ```json ... ``` si los hubiera y se queda con lo que está entre la primera { y la última }.
        private static string ExtractJson(string raw)
        {
            var text = raw.Trim();
            var start = text.IndexOf('{');
            var end = text.LastIndexOf('}');
            return start >= 0 && end > start ? text[start..(end + 1)] : text;
        }

        private static bool Same(string name, string? candidate) =>
            !string.IsNullOrWhiteSpace(candidate)
            && string.Equals(name.Trim(), candidate.Trim(), StringComparison.OrdinalIgnoreCase);

        private static string Cut(string value, int max) => value.Length <= max ? value : value[..max];

        // Minúsculas, sin repetidas, y cortado en una coma para no dejar una palabra a medias.
        private static string? NormalizeKeywords(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return null;
            }

            var items = raw
                .Split([',', ';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(k => k.ToLowerInvariant())
                .Distinct();

            var sb = new StringBuilder();
            foreach (var item in items)
            {
                var piece = sb.Length == 0 ? item : ", " + item;
                if (sb.Length + piece.Length > MaxKeywordsLength)
                {
                    break;
                }
                sb.Append(piece);
            }

            return sb.Length == 0 ? null : sb.ToString();
        }

        // Forma exacta que se le pide a Gemini en el PromptBuilder.
        private class GeminiClassification
        {
            public string? Category { get; set; }
            public string? Area { get; set; }
            public string? Sentiment { get; set; }
            public string? Priority { get; set; }
            public string? Summary { get; set; }
            public string? Keywords { get; set; }
            public int? RelatedIncidentId { get; set; }
        }
    }
}