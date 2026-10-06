using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.DTOs.SourceConfiguration
{
    public class SaveSourceConfigurationDto
    {
        public int Id { get; set; }
        public int InstitutionId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string SourceType { get; set; } = string.Empty;
        public int ExtractionFrequencyMinutes { get; set; }
        public bool IsActive { get; set; } = true;
        public Dictionary<string, string?> Values { get; set; } = new();
    }
}
