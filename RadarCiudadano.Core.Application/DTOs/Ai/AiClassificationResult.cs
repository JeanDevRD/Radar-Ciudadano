using RadarCiudadano.Core.Domain.Common.Enums;

namespace RadarCiudadano.Core.Application.DTOs.Ai
{
    public record AiClassificationResult
    {
        public bool Success { get; init; }
        public string? Error { get; init; }

        public int? CategoryId { get; init; }
        public int? AreaId { get; init; }
        public Sentiment? Sentiment { get; init; }
        public Priority? Priority { get; init; }
        public string? Summary { get; init; }
        public string? Keywords { get; init; }
        public int? SuggestedIncidentId { get; init; }   // solo sugerencia, nunca se vincula sola
        public string? ModelUsed { get; init; }

        public static AiClassificationResult Fail(string error) => new() { Success = false, Error = error };
    }
}
