using RadarCiudadano.Core.Application.DTOs.SourceConfiguration;
using RadarCiudadano.Core.Domain.Common.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.Interfaces
{
    public interface ISourceTypeDefinition
    {
        string Type { get; }                    // coincide con el nombre del enum SourceType
        string Label { get; }
        int MinFrequencyMinutes { get; }
        IReadOnlyList<SourceField> Fields { get; }
        IReadOnlyDictionary<string, object?> FixedParameters { get; }   // valores fijos del JSON, ej. "network"

        // Reglas que no se pueden expresar con los metadatos del campo (ej. "video o canal").
        IEnumerable<FieldErrorDto> ValidateRules(IReadOnlyDictionary<string, string?> values);
    }
}

