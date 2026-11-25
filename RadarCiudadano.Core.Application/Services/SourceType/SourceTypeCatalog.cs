using RadarCiudadano.Core.Application.Interfaces;
using RadarCiudadano.Core.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.Services.SourceType
{
    public class SourceTypeCatalog : ISourceTypeCatalog
    {
        public SourceTypeCatalog(IEnumerable<ISourceTypeDefinition> definitions)
        {
            All = definitions.ToList();
        }

        public IReadOnlyList<ISourceTypeDefinition> All { get; }

        public ISourceTypeDefinition? Find(string? type) =>
            All.FirstOrDefault(d => string.Equals(d.Type, type, StringComparison.OrdinalIgnoreCase));
    }
}

