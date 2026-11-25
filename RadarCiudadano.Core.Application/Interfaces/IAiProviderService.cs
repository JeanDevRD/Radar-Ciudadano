using System;
using System.Collections.Generic;
using System.Text;

namespace RadarCiudadano.Core.Application.Interfaces
{
    public interface IAiProviderService
    {
        string ModelName { get; }
        Task<string> GenerateContentAsync(string prompt, bool jsonResponse = false, CancellationToken cancellationToken = default);
    }
}
