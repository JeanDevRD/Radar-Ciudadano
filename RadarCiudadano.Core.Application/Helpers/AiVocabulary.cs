using RadarCiudadano.Core.Domain.Common.Enums;

namespace RadarCiudadano.Core.Application.Helpers
{
    public class AiVocabulary
    {
        public static readonly IReadOnlyDictionary<string, Sentiment> Sentiments =
            new Dictionary<string, Sentiment>(StringComparer.OrdinalIgnoreCase)
            {
                ["Positivo"] = Sentiment.Positive,
                ["Neutro"] = Sentiment.Neutral,
                ["Negativo"] = Sentiment.Negative,
                ["Muy Negativo"] = Sentiment.VeryNegative
            };

        public static readonly IReadOnlyDictionary<string, Priority> Priorities =
            new Dictionary<string, Priority>(StringComparer.OrdinalIgnoreCase)
            {
                ["Baja"] = Priority.Low,
                ["Media"] = Priority.Medium,
                ["Alta"] = Priority.High,
                ["Crítica"] = Priority.Critical
            };
    }
}
