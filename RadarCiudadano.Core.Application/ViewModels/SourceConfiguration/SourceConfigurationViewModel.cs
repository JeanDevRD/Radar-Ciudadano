using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.ViewModels.SourceConfiguration
{
    public class SourceConfigurationViewModel
    {
        public int Id { get; set; }
        public int InstitutionId { get; set; }
        public string? InstitutionName { get; set; }
        public string Name { get; set; } = string.Empty;
        public string SourceType { get; set; } = string.Empty;
        public int ExtractionFrequencyMinutes { get; set; }
        public DateTime? LastExecution { get; set; }
        public bool IsActive { get; set; }
    }
}
