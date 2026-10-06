using RadarCiudadano.Core.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.Interfaces
{
    public interface ISourceParametersSerializer
    {
        string Build(ISourceTypeDefinition type, IReadOnlyDictionary<string, string?> values, string? existingJson);
        Dictionary<string, string?> ReadValues(ISourceTypeDefinition type, string? json);
    }
}
