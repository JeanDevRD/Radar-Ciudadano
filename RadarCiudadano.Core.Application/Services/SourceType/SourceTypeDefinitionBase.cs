using RadarCiudadano.Core.Application.DTOs.SourceConfiguration;
using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Domain.Common.Enums;
using RadarCiudadano.Core.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.Services.SourceType
{
    public abstract class SourceTypeDefinitionBase : ISourceTypeDefinition
    {
        public abstract string Type { get; }
        public abstract string Label { get; }
        public abstract IReadOnlyList<SourceField> Fields { get; }

        // Documento: 5 minutos para correo, 30 para el resto.
        public virtual int MinFrequencyMinutes => 30;

        public virtual IReadOnlyDictionary<string, object?> FixedParameters { get; } = new Dictionary<string, object?>();

        public virtual IEnumerable<FieldErrorDto> ValidateRules(IReadOnlyDictionary<string, string?> values) => [];
    }
}
