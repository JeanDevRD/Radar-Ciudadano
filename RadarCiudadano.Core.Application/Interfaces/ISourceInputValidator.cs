using RadarCiudadano.Core.Application.DTOs.SourceConfiguration;
using RadarCiudadano.Core.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.Interfaces
{
    public interface ISourceInputValidator
    {
        List<FieldErrorDto> ValidateFrequency(ISourceTypeDefinition type, int minutes);
        List<FieldErrorDto> ValidateParameters(ISourceTypeDefinition type, IReadOnlyDictionary<string, string?> values, bool isNew);
    }
}

