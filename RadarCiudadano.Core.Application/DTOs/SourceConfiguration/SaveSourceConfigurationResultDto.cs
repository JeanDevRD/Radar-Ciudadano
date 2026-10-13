using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.DTOs.SourceConfiguration
{
    // Key: nombre del campo del formulario ("Name", "ExtractionFrequencyMinutes"...) o,
    // si IsParameter es true, la clave de un campo del tipo ("host", "apiKey"...). Vacío = error general.

    public class SaveSourceConfigurationResultDto
    {
        public int? Id { get; set; }
        public SourceConfigurationDto? Source { get; set; }
        public bool NotFound { get; set; }
        public List<FieldErrorDto> Errors { get; } = [];

        public bool Success => Source is not null && Errors.Count == 0;
    }
}
