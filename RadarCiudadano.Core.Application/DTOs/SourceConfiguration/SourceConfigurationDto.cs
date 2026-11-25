using RadarCiudadano.Core.Application.DTOs.Institution;
using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.DTOs.SourceConfiguration
{
    public class SourceConfigurationDto
    {
        public required int Id { get; set; }
        public required int InstitutionId { get; set; }
        public InstitutionDto? Institution { get; set; }

        public required string Name { get; set; }
        public required string SourceType { get; set; }
        public required int ExtractionFrequencyMinutes { get; set; }
        public string? ParametersJson { get; set; }
        public DateTime? LastExecution { get; set; }
        public bool IsActive { get; set; }
    }
}
