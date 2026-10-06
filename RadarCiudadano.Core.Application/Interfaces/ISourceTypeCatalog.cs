using RadarCiudadano.Core.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.Interfaces
{
    public interface ISourceTypeCatalog
    {
        IReadOnlyList<ISourceTypeDefinition> All { get; }
        ISourceTypeDefinition? Find(string? type);
    }
}
