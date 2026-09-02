using RadarCiudadano.Core.Domain.Common;

namespace RadarCiudadano.Core.Domain.Entities
{
    public class SourceConfiguration : BaseEntityId<int>
    {
        public required int InstitutionId { get; set; }
        public Institution? Institution { get; set; }

        public required string SourceType { get; set; }
        public required int ExtractionFrequencyMinutes { get; set; }
        public string? ParametersJson { get; set; }
        public DateTime? LastExecution { get; set; }
    }
}